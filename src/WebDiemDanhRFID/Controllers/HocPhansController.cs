using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Controllers
{
    // CRUD danh mục học phần (scaffolding + tùy biến). Chỉ Quản lý.
    [Authorize(Roles = "QuanLy")]
    public class HocPhansController : Controller
    {
        private readonly AppDbContext _context;

        public HocPhansController(AppDbContext context)
        {
            _context = context;
        }

        // GET: HocPhans
        public async Task<IActionResult> Index()
        {
            return View(await _context.HocPhans.AsNoTracking()
                .Include(h => h.LopHocPhans)
                .OrderBy(h => h.MaHP)
                .ToListAsync());
        }

        // GET: HocPhans/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var hocPhan = await _context.HocPhans.AsNoTracking()
                .Include(h => h.LopHocPhans).ThenInclude(l => l.GiangVien)
                .FirstOrDefaultAsync(m => m.MaHP == id);
            if (hocPhan == null) return NotFound();
            return View(hocPhan);
        }

        // GET: HocPhans/Create
        public IActionResult Create() => View();

        // POST: HocPhans/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaHP,TenHP,SoTinChi")] HocPhan hocPhan)
        {
            hocPhan.MaHP = hocPhan.MaHP?.Trim().ToUpperInvariant() ?? "";
            if (await _context.HocPhans.AnyAsync(h => h.MaHP == hocPhan.MaHP))
                ModelState.AddModelError(nameof(HocPhan.MaHP), "Mã học phần đã tồn tại.");

            if (ModelState.IsValid)
            {
                _context.Add(hocPhan);
                await _context.SaveChangesAsync();
                TempData["ThanhCong"] = $"Đã thêm học phần {hocPhan.MaHP}.";
                return RedirectToAction(nameof(Index));
            }
            return View(hocPhan);
        }

        // GET: HocPhans/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            var hocPhan = await _context.HocPhans.FindAsync(id);
            if (hocPhan == null) return NotFound();
            return View(hocPhan);
        }

        // POST: HocPhans/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaHP,TenHP,SoTinChi")] HocPhan hocPhan)
        {
            if (id != hocPhan.MaHP) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(hocPhan);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.HocPhans.AnyAsync(e => e.MaHP == hocPhan.MaHP)) return NotFound();
                    throw;
                }
                TempData["ThanhCong"] = $"Đã cập nhật học phần {hocPhan.MaHP}.";
                return RedirectToAction(nameof(Index));
            }
            return View(hocPhan);
        }

        // GET: HocPhans/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            var hocPhan = await _context.HocPhans.AsNoTracking()
                .Include(h => h.LopHocPhans)
                .FirstOrDefaultAsync(m => m.MaHP == id);
            if (hocPhan == null) return NotFound();
            return View(hocPhan);
        }

        // POST: HocPhans/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var hocPhan = await _context.HocPhans.FindAsync(id);
            if (hocPhan == null) return RedirectToAction(nameof(Index));

            var soLop = await _context.LopHocPhans.CountAsync(l => l.MaHP == id);
            if (soLop > 0)
            {
                TempData["Loi"] = $"Không thể xóa học phần {id}: còn {soLop} lớp học phần đang mở.";
                return RedirectToAction(nameof(Index));
            }

            _context.HocPhans.Remove(hocPhan);
            await _context.SaveChangesAsync();
            TempData["ThanhCong"] = $"Đã xóa học phần {id}.";
            return RedirectToAction(nameof(Index));
        }
    }
}
