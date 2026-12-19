using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhRFID.Models;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // Nhật ký hệ thống
    [Authorize(Roles = "QuanLy")]
    public class NhatKyController : Controller
    {
        private readonly INhatKyService _nhatKy;

        public NhatKyController(INhatKyService nhatKy)
        {
            _nhatKy = nhatKy;
        }

        // Danh sách log
        [HttpGet]
        public async Task<IActionResult> Index(LoaiLog loai = LoaiLog.QuetThe, DateOnly? ngay = null, string? tim = null, int trang = 1)
        {
            // Dọn log cũ
            await _nhatKy.XoaLogCuAsync();

            var duLieu = await _nhatKy.LayDanhSachAsync(loai, ngay, tim, trang);
            return View(duLieu);
        }

        // GET /NhatKy/ChiTiet/5
        [HttpGet]
        public async Task<IActionResult> ChiTiet(int id)
        {
            var log = await _nhatKy.LayChiTietAsync(id);
            if (log == null)
            {
                return NotFound();
            }
            return View(log);
        }

        // GET /NhatKy/Xoa/5 — trang xác nhận
        [HttpGet]
        public async Task<IActionResult> Xoa(int id)
        {
            var log = await _nhatKy.LayChiTietAsync(id);
            if (log == null)
            {
                return NotFound();
            }
            return View(log);
        }

        // POST /NhatKy/Xoa/5 — xóa thật
        [HttpPost, ActionName("Xoa"), ValidateAntiForgeryToken]
        public async Task<IActionResult> XacNhanXoa(int id, LoaiLog loai)
        {
            bool daXoa = await _nhatKy.XoaAsync(id);
            if (daXoa)
            {
                TempData["ThanhCong"] = $"Đã xóa log #{id}.";
            }
            else
            {
                TempData["Loi"] = $"Không tìm thấy log #{id}.";
            }
            return RedirectToAction(nameof(Index), new { loai });
        }
    }
}
