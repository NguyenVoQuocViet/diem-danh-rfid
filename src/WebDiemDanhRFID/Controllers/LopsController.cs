using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Controllers
{
    // CRUD lớp sinh hoạt (scaffolding + tùy biến). Chỉ Quản lý.
    [Authorize(Roles = "QuanLy")]
    public class LopsController : Controller
    {
        private readonly AppDbContext _context;

        public LopsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Lops
        public async Task<IActionResult> Index()
        {
            ViewData["SoSinhVien"] = await _context.SinhViens
                .Where(s => s.MaLop != null)
                .GroupBy(s => s.MaLop!)
                .ToDictionaryAsync(g => g.Key, g => g.Count());
            return View(await _context.Lops.AsNoTracking().OrderBy(l => l.MaLop).ToListAsync());
        }

        // GET: Lops/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var lop = await _context.Lops.AsNoTracking()
                .Include(l => l.SinhViens.OrderBy(s => s.MSSV))
                .FirstOrDefaultAsync(m => m.MaLop == id);
            if (lop == null) return NotFound();
            return View(lop);
        }

        // GET: Lops/Create
        public IActionResult Create() => View();

        // POST: Lops/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaLop,Nganh,Khoa")] Lop lop)
        {
            lop.MaLop = lop.MaLop?.Trim() ?? "";
            if (await _context.Lops.AnyAsync(l => l.MaLop == lop.MaLop))
                ModelState.AddModelError(nameof(Lop.MaLop), "Mã lớp đã tồn tại.");

            if (ModelState.IsValid)
            {
                _context.Add(lop);
                await _context.SaveChangesAsync();
                TempData["ThanhCong"] = $"Đã thêm lớp {lop.MaLop}.";
                return RedirectToAction(nameof(Index));
            }
            return View(lop);
        }

        // GET: Lops/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            var lop = await _context.Lops.FindAsync(id);
            if (lop == null) return NotFound();
            return View(lop);
        }

        // POST: Lops/Edit/5 — mã lớp (khóa chính) không đổi được
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaLop,Nganh,Khoa")] Lop lop)
        {
            if (id != lop.MaLop) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(lop);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.Lops.AnyAsync(e => e.MaLop == lop.MaLop)) return NotFound();
                    throw;
                }
                TempData["ThanhCong"] = $"Đã cập nhật lớp {lop.MaLop}.";
                return RedirectToAction(nameof(Index));
            }
            return View(lop);
        }

        // GET: Lops/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            var lop = await _context.Lops.AsNoTracking().FirstOrDefaultAsync(m => m.MaLop == id);
            if (lop == null) return NotFound();
            ViewData["SoSinhVien"] = await _context.SinhViens.CountAsync(s => s.MaLop == id);
            return View(lop);
        }

        // POST: Lops/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var lop = await _context.Lops.FindAsync(id);
            if (lop == null) return RedirectToAction(nameof(Index));

            var soSV = await _context.SinhViens.CountAsync(s => s.MaLop == id);
            if (soSV > 0)
            {
                TempData["Loi"] = $"Không thể xóa lớp {id}: còn {soSV} sinh viên thuộc lớp này.";
                return RedirectToAction(nameof(Index));
            }

            _context.Lops.Remove(lop);
            await _context.SaveChangesAsync();
            TempData["ThanhCong"] = $"Đã xóa lớp {id}.";
            return RedirectToAction(nameof(Index));
        }
    }
}
