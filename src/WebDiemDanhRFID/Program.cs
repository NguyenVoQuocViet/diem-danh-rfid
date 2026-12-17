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

            // Add services to the container.
            // Bộ lọc toàn cục: còn mật khẩu mặc định → chỉ được vào trang đổi mật khẩu
            builder.Services.AddControllersWithViews(o => o.Filters.Add<BatDoiMatKhauFilter>());

            // Chuỗi kết nối: dev đặt trong appsettings.Development.json,
            // prod (Azure) đặt qua App Service → Connection strings (tên DiemDanhConnection).
            var connectionString = builder.Configuration.GetConnectionString("DiemDanhConnection");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Chưa cấu hình chuỗi kết nối 'DiemDanhConnection'.");
            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(connectionString));

            // Nghiệp vụ
            builder.Services.AddScoped<IDiemDanhService, DiemDanhService>();
            builder.Services.AddSingleton<ITheLaGanDay, TheLaGanDay>();
            builder.Services.AddScoped<ITaiKhoanService, TaiKhoanService>();
            builder.Services.AddScoped<IThongKeService, ThongKeService>();
            builder.Services.AddScoped<IXuatBaoCaoService, XuatBaoCaoService>();

            // Nhật ký hệ thống: bảng Logs (bước 10)
            builder.Services.AddScoped<INhatKyService, NhatKyService>();

            // QuestPDF (xuất PDF) miễn phí với giấy phép Community cho dự án cá nhân / học tập
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
            // Băm mật khẩu: PasswordHasher của ASP.NET Core (PBKDF2, có salt)
            builder.Services.AddScoped<IPasswordHasher<NguoiDung>, PasswordHasher<NguoiDung>>();

            // Realtime
            builder.Services.AddSignalR();

            // Đăng nhập bằng cookie; vai trò lấy từ NguoiDungs.VaiTro (mục 7)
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
                    // Mỗi request: tài khoản bị xóa / đổi mật khẩu / đổi vai trò → cookie cũ mất hiệu lực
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

            // Mặc định MỌI trang đều phải đăng nhập; trang công khai ghi rõ [AllowAnonymous].
            // Phân quyền theo vai trò đặt bằng [Authorize(Roles = ...)] trên từng controller.
            builder.Services.AddAuthorizationBuilder()
                .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

            builder.Services.AddMemoryCache();   // đếm lần sai mật khẩu (khóa tạm theo tài khoản)

            // Chặn spam POST đăng nhập theo IP. Nới lỏng vì cả lớp có thể dùng chung một IP WiFi;
            // chống dò mật khẩu chính là khóa tạm theo tài khoản (TaiKhoanService).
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

            // Tài khoản có MatKhauHash = 'PLACEHOLDER_HASH' → đặt mật khẩu mặc định (xem TaiKhoanService.MatKhauMacDinh)
            // (băm bằng PasswordHasher). Người dùng bị bắt đổi ở lần đăng nhập đầu.
            using (var scope = app.Services.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<ITaiKhoanService>().KhoiTaoMatKhauAsync().GetAwaiter().GetResult();

                // Dọn log cũ hơn 1 năm mỗi khi web khởi động
                scope.ServiceProvider.GetRequiredService<INhatKyService>().XoaLogCuAsync().GetAwaiter().GetResult();
            }

            // Configure the HTTP request pipeline.
            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();
            app.UseRateLimiter();

            app.MapStaticAssets().AllowAnonymous();   // CSS/JS cho trang đăng nhập
            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            app.MapHub<DiemDanhHub>("/hubs/diemdanh");

            // Kiểm tra kết nối database: GET /health/db
            app.MapGet("/health/db", async (AppDbContext db) =>
            {
                try
                {
                    var ok = await db.Database.CanConnectAsync();
                    return ok
                        ? Results.Ok(new { ketNoi = true, database = db.Database.GetDbConnection().Database })
                        : Results.Problem("Không kết nối được database.");
                }
                catch (Exception ex)
                {
                    return Results.Problem(ex.Message);
                }
            }).AllowAnonymous();

            // Chỉ dev: đọc thử toàn bộ cột của 12 bảng để xác nhận model EF khớp database.
            if (app.Environment.IsDevelopment())
            {
                app.MapGet("/health/data", async (AppDbContext db) => Results.Ok(new
                {
                    Tiets = (await db.Tiets.AsNoTracking().ToListAsync()).Count,
                    Lops = (await db.Lops.AsNoTracking().ToListAsync()).Count,
                    SinhViens = (await db.SinhViens.AsNoTracking().ToListAsync()).Count,
                    NguoiDungs = (await db.NguoiDungs.AsNoTracking().ToListAsync()).Count,
                    ThietBis = (await db.ThietBis.AsNoTracking().ToListAsync()).Count,
                    HocPhans = (await db.HocPhans.AsNoTracking().ToListAsync()).Count,
                    LopHocPhans = (await db.LopHocPhans.AsNoTracking().ToListAsync()).Count,
                    LichHocs = (await db.LichHocs.AsNoTracking().ToListAsync()).Count,
                    DangKyHocPhans = (await db.DangKyHocPhans.AsNoTracking().ToListAsync()).Count,
                    BuoiHocs = (await db.BuoiHocs.AsNoTracking().ToListAsync()).Count,
                    DiemDanhs = (await db.DiemDanhs.AsNoTracking().ToListAsync()).Count,
                    Logs = (await db.Logs.AsNoTracking().ToListAsync()).Count,
                    LichMau = await db.LichHocs.AsNoTracking()
                        .OrderBy(l => l.MaLich)
                        .Select(l => new
                        {
                            l.MaLich,
                            l.MaLHP,
                            TenHP = l.LopHocPhan.HocPhan.TenHP,
                            GiangVien = l.LopHocPhan.GiangVien != null ? l.LopHocPhan.GiangVien.HoTen : null,
                            l.Thu,
                            GioBatDau = l.TietBatDauNav.GioBatDau,
                            GioKetThuc = l.TietKetThucNav.GioKetThuc,
                            l.Phong,
                            SoSVDangKy = l.LopHocPhan.DangKyHocPhans.Count
                        })
                        .Take(3).ToListAsync(),
                    BuoiMau = await db.BuoiHocs.AsNoTracking()
                        .Select(b => new { b.MaBuoiHoc, b.Ngay, b.TrangThai, b.MocDiMuonPhut, b.LichHoc.Phong })
                        .ToListAsync()
                })).AllowAnonymous();
            }

            app.Run();
        }
    }
}
