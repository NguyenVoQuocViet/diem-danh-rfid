using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Models;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // Đăng nhập / đăng xuất / đổi mật khẩu (cookie authentication).
    public class TaiKhoanController : Controller
    {
        public const string ChinhSachGioiHanDangNhap = "dang-nhap";

        private readonly ITaiKhoanService _taiKhoan;
        private readonly ILogger<TaiKhoanController> _logger;

        public TaiKhoanController(ITaiKhoanService taiKhoan, ILogger<TaiKhoanController> logger)
        {
            _taiKhoan = taiKhoan;
            _logger = logger;
        }

        [HttpGet, AllowAnonymous]
        public IActionResult DangNhap(string? returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true) return VeTrangChinh(User.IsInRole(nameof(VaiTro.SinhVien)) ? VaiTro.SinhVien : VaiTro.GiangVien);
            return View(new DangNhapDto { ReturnUrl = returnUrl });
        }

        [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
        [EnableRateLimiting(ChinhSachGioiHanDangNhap)]   // chặn spam request theo IP (nới lỏng)
        public async Task<IActionResult> DangNhap(DangNhapDto dto)
        {
            if (!ModelState.IsValid) return View(dto);

            // Chống dò mật khẩu: sai 5 lần → khóa tài khoản đó 5 phút
            if (_taiKhoan.PhutConKhoa(dto.TenDangNhap) is int phut)
            {
                ModelState.AddModelError("", $"Tài khoản tạm khóa do nhập sai mật khẩu nhiều lần. Thử lại sau {phut} phút.");
                dto.MatKhau = "";
                return View(dto);
            }

            var nd = await _taiKhoan.XacThucAsync(dto.TenDangNhap, dto.MatKhau);
            if (nd == null)
            {
                _logger.LogInformation("Đăng nhập thất bại: {TenDangNhap}", dto.TenDangNhap);
                // Không nói rõ sai tên hay sai mật khẩu
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
                dto.MatKhau = "";
                return View(dto);
            }

            // Mật khẩu vẫn là mặc định (= tên đăng nhập) → bắt đổi trước khi dùng hệ thống
            var phaiDoi = TaiKhoanService.LaMatKhauMacDinh(nd, dto.MatKhau);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                _taiKhoan.TaoPrincipal(nd, phaiDoi),
                new AuthenticationProperties { IsPersistent = dto.GhiNho });

            if (phaiDoi) return RedirectToAction(nameof(DoiMatKhau));
            if (!string.IsNullOrEmpty(dto.ReturnUrl) && Url.IsLocalUrl(dto.ReturnUrl)) return LocalRedirect(dto.ReturnUrl);
            return VeTrangChinh(nd.VaiTro);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DangXuat()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(DangNhap));
        }

        // Mọi vai trò đều đổi được mật khẩu của mình
        [HttpGet, Authorize]
        public IActionResult DoiMatKhau() => View(new DoiMatKhauDto());

        [HttpPost, Authorize, ValidateAntiForgeryToken]
        public async Task<IActionResult> DoiMatKhau(DoiMatKhauDto dto)
        {
            if (!ModelState.IsValid) return View(dto);

            var nguoi = User.LayNguoiThucHien();
            var kq = await _taiKhoan.DoiMatKhauAsync(nguoi.MaND, dto.MatKhauCu, dto.MatKhauMoi);
            if (!kq.ThanhCong)
            {
                ModelState.AddModelError(nameof(DoiMatKhauDto.MatKhauCu), kq.ThongBao);
                return View(new DoiMatKhauDto());
            }

            // Ghi lại cookie với "phiên bản" mới để phiên hiện tại không bị đăng xuất
            // (principal mới không còn claim PhaiDoiMatKhau)
            var laLanDau = User.HasClaim(TaiKhoanService.ClaimPhaiDoiMatKhau, "1");
            var nd = await _taiKhoan.LayTheoMaAsync(nguoi.MaND);
            if (nd != null)
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, _taiKhoan.TaoPrincipal(nd, false));

            TempData["ThanhCong"] = kq.ThongBao;
            if (laLanDau && nd != null) return VeTrangChinh(nd.VaiTro);
            return RedirectToAction(nameof(DoiMatKhau));
        }

        [HttpGet, AllowAnonymous]
        public IActionResult TuChoi() => View();

        private IActionResult VeTrangChinh(VaiTro vaiTro) =>
            vaiTro == VaiTro.SinhVien ? RedirectToAction("Index", "ChuyenCan") : RedirectToAction("Index", "BuoiHoc");
    }
}
