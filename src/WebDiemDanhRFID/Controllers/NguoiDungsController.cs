using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Models;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // Quản lý tài khoản & phân quyền (chỉ Quản lý). Băm mật khẩu nằm trong TaiKhoanService.
    [Authorize(Roles = nameof(VaiTro.QuanLy))]
    public class NguoiDungsController : Controller
    {
        private readonly ITaiKhoanService _taiKhoan;
        private readonly AppDbContext _db;

        public NguoiDungsController(ITaiKhoanService taiKhoan, AppDbContext db)
        {
            _taiKhoan = taiKhoan;
            _db = db;
        }

        public async Task<IActionResult> Index(VaiTro? vaiTro)
        {
            ViewData["LocVaiTro"] = vaiTro;
            ViewData["SoSVChuaCoTK"] = await _db.SinhViens.CountAsync(s => !s.TaiKhoans.Any());
            return View(await _taiKhoan.LayDanhSachAsync(vaiTro));
        }

        public async Task<IActionResult> Create()
        {
            await NapDuLieuForm(null);
            return View(new TaiKhoanFormDto());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TaiKhoanFormDto dto)
        {
            if (ModelState.IsValid)
            {
                var kq = await _taiKhoan.TaoAsync(dto);
                if (kq.ThanhCong) { TempData["ThanhCong"] = kq.ThongBao; return RedirectToAction(nameof(Index)); }
                ModelState.AddModelError("", kq.ThongBao);
            }
            await NapDuLieuForm(null);
            return View(dto);
        }

        public async Task<IActionResult> Edit(string? id)
        {
            var nd = id == null ? null : await _taiKhoan.LayTheoMaAsync(id);
            if (nd == null) return NotFound();
            await NapDuLieuForm(nd.MaND);
            return View(new TaiKhoanFormDto { MaND = nd.MaND, TenDangNhap = nd.TenDangNhap, VaiTro = nd.VaiTro, HoTen = nd.HoTen, MSSV = nd.MSSV });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, TaiKhoanFormDto dto)
        {
            if (id != dto.MaND) return NotFound();
            if (ModelState.IsValid)
            {
                var kq = await _taiKhoan.CapNhatAsync(User.LayNguoiThucHien().MaND, dto);
                if (kq.ThanhCong) { TempData["ThanhCong"] = kq.ThongBao; return RedirectToAction(nameof(Index)); }
                ModelState.AddModelError("", kq.ThongBao);
            }
            await NapDuLieuForm(id);
            return View(dto);
        }

        public async Task<IActionResult> DatMatKhau(string? id)
        {
            var nd = id == null ? null : await _taiKhoan.LayTheoMaAsync(id);
            if (nd == null) return NotFound();
            return View(nd);
        }

        // Đặt lại về mật khẩu mặc định (= tên đăng nhập)
        [HttpPost, ActionName("DatMatKhau"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DatMatKhauConfirmed(string id)
        {
            var kq = await _taiKhoan.DatLaiMatKhauAsync(id);
            TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(string? id)
        {
            var nd = id == null ? null : await _taiKhoan.LayTheoMaAsync(id);
            if (nd == null) return NotFound();
            ViewData["SoLop"] = await _db.LopHocPhans.CountAsync(l => l.MaGV == nd.MaND);
            ViewData["LaMinh"] = nd.MaND == User.LayNguoiThucHien().MaND;
            return View(nd);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var kq = await _taiKhoan.XoaAsync(User.LayNguoiThucHien().MaND, id);
            TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoChoSinhVien()
        {
            var kq = await _taiKhoan.TaoChoSinhVienAsync();
            TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
            return RedirectToAction(nameof(Index));
        }

        // Sinh viên chưa có tài khoản (+ SV của chính tài khoản đang sửa)
        private async Task NapDuLieuForm(string? maND)
        {
            var ds = await _db.SinhViens
                .Where(s => !s.TaiKhoans.Any() || s.TaiKhoans.Any(t => t.MaND == maND))
                .OrderBy(s => s.MSSV)
                .Select(s => new { s.MSSV, Ten = s.MSSV + " – " + s.HoTen })
                .ToListAsync();
            ViewData["MSSV"] = new SelectList(ds, "MSSV", "Ten");
            ViewData["LaSua"] = maND != null;
            ViewData["LaMinh"] = maND != null && maND == User.LayNguoiThucHien().MaND;
        }
    }
}
