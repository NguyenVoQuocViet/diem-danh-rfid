using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Controllers;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Hubs;
using WebDiemDanhRFID.Models;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Bắt đổi mật khẩu mặc định trước khi dùng
            builder.Services.AddControllersWithViews(o => o.Filters.Add<BatDoiMatKhauFilter>());

            // Kết nối database
            var connectionString = builder.Configuration.GetConnectionString("DiemDanhConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối 'DiemDanhConnection'.");
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString, sql =>
                    sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null)));

            // Đăng ký service
            builder.Services.AddScoped<IDiemDanhService, DiemDanhService>();
            builder.Services.AddSingleton<ITheLaGanDay, TheLaGanDay>();
            builder.Services.AddScoped<ITaiKhoanService, TaiKhoanService>();
            builder.Services.AddScoped<IThongKeService, ThongKeService>();
            builder.Services.AddScoped<IXuatBaoCaoService, XuatBaoCaoService>();

            // Nhật ký hệ thống
            builder.Services.AddScoped<INhatKyService, NhatKyService>();

            // Xuất PDF
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
            // Băm mật khẩu
            builder.Services.AddScoped<IPasswordHasher<NguoiDung>, PasswordHasher<NguoiDung>>();

            // Realtime
            builder.Services.AddSignalR();

            // Đăng nhập bằng cookie, vai trò lấy từ NguoiDungs.VaiTro
            builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    options.LoginPath = "/TaiKhoan/DangNhap";
                    options.AccessDeniedPath = "/TaiKhoan/TuChoi";
                    options.ExpireTimeSpan = TimeSpan.FromHours(8);
                    options.SlidingExpiration = true;
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                    options.Cookie.Name = "DiemDanhRFID.Auth";
                    // Kiểm tra phiên đăng nhập còn hợp lệ
                    options.Events.OnValidatePrincipal = async ctx =>
                    {
                        var taiKhoan = ctx.HttpContext.RequestServices.GetRequiredService<ITaiKhoanService>();
                        if (ctx.Principal == null || !await taiKhoan.PhienConHieuLucAsync(ctx.Principal))
                        {
                            ctx.RejectPrincipal();
                            await ctx.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        }
                    };
                });

            // Mặc định phải đăng nhập
            builder.Services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

            builder.Services.AddMemoryCache();

            // Giới hạn số lần đăng nhập theo IP
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.AddPolicy(TaiKhoanController.ChinhSachGioiHanDangNhap, ctx =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        ctx.Connection.RemoteIpAddress?.ToString() ?? "khong-ro",
                        _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
                options.OnRejected = async (ctx, ct) =>
                {
                    ctx.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
                    await ctx.HttpContext.Response.WriteAsync("Quá nhiều yêu cầu đăng nhập từ địa chỉ này. Vui lòng thử lại sau 1 phút.", ct);
                };
            });

            var app = builder.Build();

            // Khởi tạo mật khẩu mặc định cho tài khoản mới
            using (var scope = app.Services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<ITaiKhoanService>().KhoiTaoMatKhauAsync().GetAwaiter().GetResult();

                // Dọn log cũ
                scope.ServiceProvider.GetRequiredService<INhatKyService>().XoaLogCuAsync().GetAwaiter().GetResult();
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseRateLimiter();

            app.MapStaticAssets().AllowAnonymous();
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapHub<DiemDanhHub>("/hubs/diemdanh");

            // Health check
            app.MapGet("/health/db", async (AppDbContext db) =>
            {
                try
                {
                    var ok = await db.Database.CanConnectAsync();
                    return ok ? Results.Ok(new { ketNoi = true, database = db.Database.GetDbConnection().Database }) : Results.Problem("Không kết nối được database.");
                }
                catch (Exception ex)
                {
                    return Results.Problem(ex.Message);
                }
            }).AllowAnonymous();

            app.Run();
        }
    }
}
