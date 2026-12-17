using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Controllers
{
    // CRUD đầu đọc thẻ ESP32 (scaffolding + tùy biến). Chỉ Quản lý.
    // MaTB phải trùng DEVICE_ID nạp trong firmware; Phong phải trùng LichHocs.Phong.
    [Authorize(Roles = "QuanLy")]
    public class ThietBisController : Controller
    {
        private readonly AppDbContext _context;

        public ThietBisController(AppDbContext context)
        {
            _context = context;
        }

        // GET: ThietBis
        public async Task<IActionResult> Index()
        {
            return View(await _context.ThietBis.AsNoTracking().OrderBy(t => t.Phong).ThenBy(t => t.MaTB).ToListAsync());
        }

        // GET: ThietBis/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var thietBi = await _context.ThietBis.AsNoTracking().FirstOrDefaultAsync(m => m.MaTB == id);
            if (thietBi == null) return NotFound();
            ViewData["SoLuotCham"] = await _context.DiemDanhs.CountAsync(d => d.MaTB == id);
            ViewData["SoLich"] = await _context.LichHocs.CountAsync(l => l.Phong == thietBi.Phong);
            return View(thietBi);
        }

        // GET: ThietBis/Create
        public async Task<IActionResult> Create()
        {
            await NapDuLieuForm();
            return View(new ThietBi());
        }

        // POST: ThietBis/Create — LanKetNoiCuoi do API cập nhật, không nhập tay
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaTB,Phong,DangHoatDong")] ThietBi thietBi)
        {
            thietBi.MaTB = thietBi.MaTB?.Trim() ?? "";
            thietBi.Phong = string.IsNullOrWhiteSpace(thietBi.Phong) ? null : thietBi.Phong.Trim().ToUpperInvariant();
            if (await _context.ThietBis.AnyAsync(t => t.MaTB == thietBi.MaTB))
                ModelState.AddModelError(nameof(ThietBi.MaTB), "Mã thiết bị đã tồn tại.");

            if (ModelState.IsValid)
            {
                _context.Add(thietBi);
                await _context.SaveChangesAsync();
                TempData["ThanhCong"] = $"Đã thêm thiết bị {thietBi.MaTB}. Nạp DEVICE_ID = \"{thietBi.MaTB}\" vào firmware ESP32.";
                return RedirectToAction(nameof(Index));
            }
            await NapDuLieuForm();
            return View(thietBi);
        }

        // GET: ThietBis/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            var thietBi = await _context.ThietBis.FindAsync(id);
            if (thietBi == null) return NotFound();
            await NapDuLieuForm();
            return View(thietBi);
        }

        // POST: ThietBis/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaTB,Phong,DangHoatDong")] ThietBi thietBi)
        {
            if (id != thietBi.MaTB) return NotFound();
            thietBi.Phong = string.IsNullOrWhiteSpace(thietBi.Phong) ? null : thietBi.Phong.Trim().ToUpperInvariant();

            if (ModelState.IsValid)
            {
                var goc = await _context.ThietBis.FindAsync(id);
                if (goc == null) return NotFound();
                // Chỉ cập nhật các cột cho phép; giữ nguyên LanKetNoiCuoi
                goc.Phong = thietBi.Phong;
                goc.DangHoatDong = thietBi.DangHoatDong;
                await _context.SaveChangesAsync();
                TempData["ThanhCong"] = $"Đã cập nhật thiết bị {id}.";
                return RedirectToAction(nameof(Index));
            }
            await NapDuLieuForm();
            return View(thietBi);
        }

        // GET: ThietBis/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            var thietBi = await _context.ThietBis.AsNoTracking().FirstOrDefaultAsync(m => m.MaTB == id);
            if (thietBi == null) return NotFound();
            ViewData["SoLuotCham"] = await _context.DiemDanhs.CountAsync(d => d.MaTB == id);
            return View(thietBi);
        }

        // POST: ThietBis/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var thietBi = await _context.ThietBis.FindAsync(id);
            if (thietBi == null) return RedirectToAction(nameof(Index));

            var soLuot = await _context.DiemDanhs.CountAsync(d => d.MaTB == id);
            if (soLuot > 0)
            {
                TempData["Loi"] = $"Không thể xóa thiết bị {id}: đã ghi nhận {soLuot} lượt điểm danh. Hãy tắt \"Đang hoạt động\" thay vì xóa.";
                return RedirectToAction(nameof(Index));
            }

            _context.ThietBis.Remove(thietBi);
            await _context.SaveChangesAsync();
            TempData["ThanhCong"] = $"Đã xóa thiết bị {id}.";
            return RedirectToAction(nameof(Index));
        }

        // Gợi ý phòng từ lịch học
        private async Task NapDuLieuForm()
        {
            ViewData["DsPhong"] = await _context.LichHocs.AsNoTracking()
                .Where(l => l.Phong != null).Select(l => l.Phong!).Distinct().OrderBy(p => p).ToListAsync();
        }
    }
}
