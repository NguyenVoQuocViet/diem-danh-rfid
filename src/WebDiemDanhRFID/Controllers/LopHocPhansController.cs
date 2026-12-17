using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Controllers
{
    // CRUD lớp học phần (scaffolding + tùy biến). Chỉ Quản lý.
    [Authorize(Roles = "QuanLy")]
    public class LopHocPhansController : Controller
    {
        private readonly AppDbContext _context;

        public LopHocPhansController(AppDbContext context)
        {
            _context = context;
        }

        // GET: LopHocPhans
        public async Task<IActionResult> Index()
        {
            var ds = await _context.LopHocPhans.AsNoTracking()
                .Include(l => l.HocPhan)
                .Include(l => l.GiangVien)
                .Include(l => l.LichHocs)
                .Include(l => l.DangKyHocPhans)
                .OrderBy(l => l.MaLHP)
                .ToListAsync();
            return View(ds);
        }

        // GET: LopHocPhans/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var lopHocPhan = await _context.LopHocPhans.AsNoTracking()
                .Include(l => l.HocPhan)
                .Include(l => l.GiangVien)
                .Include(l => l.LichHocs.OrderBy(x => x.Thu).ThenBy(x => x.TietBatDau)).ThenInclude(x => x.TietBatDauNav)
                .Include(l => l.LichHocs).ThenInclude(x => x.TietKetThucNav)
                .Include(l => l.DangKyHocPhans.OrderBy(d => d.MSSV)).ThenInclude(d => d.SinhVien)
                .AsSplitQuery()
                .FirstOrDefaultAsync(m => m.MaLHP == id);
            if (lopHocPhan == null) return NotFound();
            return View(lopHocPhan);
        }

        // GET: LopHocPhans/Create
        public async Task<IActionResult> Create()
        {
            await NapDuLieuForm(null, null);
            return View(new LopHocPhan());
        }

        // POST: LopHocPhans/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaLHP,MaHP,Nhom,MaGV,NguongVangToiDa")] LopHocPhan lopHocPhan)
        {
            lopHocPhan.MaLHP = lopHocPhan.MaLHP?.Trim().ToUpperInvariant() ?? "";
            if (await _context.LopHocPhans.AnyAsync(l => l.MaLHP == lopHocPhan.MaLHP))
                ModelState.AddModelError(nameof(LopHocPhan.MaLHP), "Mã lớp học phần đã tồn tại.");
            await KiemTraGiangVien(lopHocPhan.MaGV);

            if (ModelState.IsValid)
            {
                _context.Add(lopHocPhan);
                await _context.SaveChangesAsync();
                TempData["ThanhCong"] = $"Đã thêm lớp học phần {lopHocPhan.MaLHP}. Hãy thêm lịch học cho lớp.";
                return RedirectToAction(nameof(Details), new { id = lopHocPhan.MaLHP });
            }
            await NapDuLieuForm(lopHocPhan.MaHP, lopHocPhan.MaGV);
            return View(lopHocPhan);
        }

        // GET: LopHocPhans/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            var lopHocPhan = await _context.LopHocPhans.FindAsync(id);
            if (lopHocPhan == null) return NotFound();
            await NapDuLieuForm(lopHocPhan.MaHP, lopHocPhan.MaGV);
            return View(lopHocPhan);
        }

        // POST: LopHocPhans/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MaLHP,MaHP,Nhom,MaGV,NguongVangToiDa")] LopHocPhan lopHocPhan)
        {
            if (id != lopHocPhan.MaLHP) return NotFound();
            await KiemTraGiangVien(lopHocPhan.MaGV);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(lopHocPhan);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.LopHocPhans.AnyAsync(e => e.MaLHP == lopHocPhan.MaLHP)) return NotFound();
                    throw;
                }
                TempData["ThanhCong"] = $"Đã cập nhật lớp học phần {lopHocPhan.MaLHP}.";
                return RedirectToAction(nameof(Index));
            }
            await NapDuLieuForm(lopHocPhan.MaHP, lopHocPhan.MaGV);
            return View(lopHocPhan);
        }

        // GET: LopHocPhans/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            var lopHocPhan = await _context.LopHocPhans.AsNoTracking()
                .Include(l => l.HocPhan)
                .Include(l => l.GiangVien)
                .FirstOrDefaultAsync(m => m.MaLHP == id);
            if (lopHocPhan == null) return NotFound();
            ViewData["LyDoKhongXoa"] = await LyDoKhongXoa(id);
            return View(lopHocPhan);
        }

        // POST: LopHocPhans/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var lopHocPhan = await _context.LopHocPhans.FindAsync(id);
            if (lopHocPhan == null) return RedirectToAction(nameof(Index));

            var lyDo = await LyDoKhongXoa(id);
            if (lyDo != null)
            {
                TempData["Loi"] = $"Không thể xóa lớp học phần {id}: {lyDo}.";
                return RedirectToAction(nameof(Index));
            }

            _context.LopHocPhans.Remove(lopHocPhan);
            await _context.SaveChangesAsync();
            TempData["ThanhCong"] = $"Đã xóa lớp học phần {id}.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- hỗ trợ ----------

        private async Task NapDuLieuForm(string? maHP, string? maGV)
        {
            var hocPhans = await _context.HocPhans.AsNoTracking().OrderBy(h => h.MaHP)
                .Select(h => new { h.MaHP, Ten = h.MaHP + " – " + h.TenHP })
                .ToListAsync();
            ViewData["MaHP"] = new SelectList(hocPhans, "MaHP", "Ten", maHP);

            // Chỉ người dùng có vai trò Giảng viên
            var giangViens = await _context.NguoiDungs.AsNoTracking()
                .Where(n => n.VaiTro == VaiTro.GiangVien)
                .OrderBy(n => n.HoTen)
                .Select(n => new { n.MaND, Ten = (n.HoTen ?? n.TenDangNhap) + " (" + n.MaND + ")" })
                .ToListAsync();
            ViewData["MaGV"] = new SelectList(giangViens, "MaND", "Ten", maGV);
        }

        private async Task KiemTraGiangVien(string? maGV)
        {
            if (string.IsNullOrEmpty(maGV)) return;
            if (!await _context.NguoiDungs.AnyAsync(n => n.MaND == maGV && n.VaiTro == VaiTro.GiangVien))
                ModelState.AddModelError(nameof(LopHocPhan.MaGV), "Người được chọn không phải giảng viên.");
        }

        private async Task<string?> LyDoKhongXoa(string maLHP)
        {
            var lich = await _context.LichHocs.CountAsync(l => l.MaLHP == maLHP);
            var dk = await _context.DangKyHocPhans.CountAsync(d => d.MaLHP == maLHP);
            var lyDo = new List<string>();
            if (lich > 0) lyDo.Add($"{lich} lịch học");
            if (dk > 0) lyDo.Add($"{dk} sinh viên đăng ký");
            return lyDo.Count == 0 ? null : "còn " + string.Join(", ", lyDo);
        }
    }
}
