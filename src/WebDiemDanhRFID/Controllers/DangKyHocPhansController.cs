using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Models;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // Đăng ký học phần (scaffolding + tùy biến). Chỉ Quản lý.
    // Khóa chính KÉP (MSSV, MaLHP): mọi thao tác dùng cả hai giá trị.
    // Bỏ Edit/Details của scaffold vì bản ghi chỉ có thêm NgayDangKy; đổi lớp = xóa + đăng ký lại.
    [Authorize(Roles = "QuanLy")]
    public class DangKyHocPhansController : Controller
    {
        private readonly AppDbContext _context;

        public DangKyHocPhansController(AppDbContext context)
        {
            _context = context;
        }

        // GET: DangKyHocPhans?maLHP=...&q=...
        public async Task<IActionResult> Index(string? maLHP, string? q)
        {
            var ds = _context.DangKyHocPhans.AsNoTracking()
                .Include(d => d.LopHocPhan).ThenInclude(l => l.HocPhan)
                .Include(d => d.SinhVien)
                .AsQueryable();
            if (!string.IsNullOrEmpty(maLHP)) ds = ds.Where(d => d.MaLHP == maLHP);
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                ds = ds.Where(d => d.MSSV.Contains(q) || d.SinhVien.HoTen.Contains(q));
            }

            ViewData["MaLHP"] = await DsLopHocPhan(maLHP);
            ViewData["LocMaLHP"] = maLHP;
            ViewData["q"] = q;
            return View(await ds.OrderBy(d => d.MaLHP).ThenBy(d => d.MSSV).ToListAsync());
        }

        // GET: DangKyHocPhans/Create?maLHP=...&maLop=...
        // Chọn lớp học phần, rồi tick nhiều sinh viên (chưa đăng ký lớp đó) để đăng ký một lần.
        public async Task<IActionResult> Create(string? maLHP, string? maLop)
        {
            ViewData["MaLHP"] = await DsLopHocPhan(maLHP);
            ViewData["MaLop"] = new SelectList(await _context.Lops.OrderBy(l => l.MaLop).Select(l => l.MaLop).ToListAsync(), maLop);
            ViewData["ChonMaLHP"] = maLHP;
            ViewData["ChonMaLop"] = maLop;
            ViewData["NgayDangKy"] = GioVietNam.HomNay();

            var chuaDangKy = new List<SinhVien>();
            if (!string.IsNullOrEmpty(maLHP))
            {
                var q = _context.SinhViens.AsNoTracking()
                    .Where(s => !s.DangKyHocPhans.Any(d => d.MaLHP == maLHP));
                if (!string.IsNullOrEmpty(maLop)) q = q.Where(s => s.MaLop == maLop);
                chuaDangKy = await q.OrderBy(s => s.MSSV).ToListAsync();
            }
            return View(chuaDangKy);
        }

        // POST: DangKyHocPhans/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string maLHP, List<string> mssv, DateOnly? ngayDangKy)
        {
            if (!await _context.LopHocPhans.AnyAsync(l => l.MaLHP == maLHP))
            {
                TempData["Loi"] = "Hãy chọn lớp học phần.";
                return RedirectToAction(nameof(Create));
            }
            if (mssv.Count == 0)
            {
                TempData["Loi"] = "Chưa chọn sinh viên nào.";
                return RedirectToAction(nameof(Create), new { maLHP });
            }

            // Bỏ những SV không tồn tại hoặc đã đăng ký (tránh trùng khóa chính)
            var hopLe = await _context.SinhViens
                .Where(s => mssv.Contains(s.MSSV) && !s.DangKyHocPhans.Any(d => d.MaLHP == maLHP))
                .Select(s => s.MSSV)
                .ToListAsync();
            var ngay = ngayDangKy ?? GioVietNam.HomNay();
            _context.DangKyHocPhans.AddRange(hopLe.Select(m => new DangKyHocPhan { MSSV = m, MaLHP = maLHP, NgayDangKy = ngay }));
            await _context.SaveChangesAsync();

            TempData["ThanhCong"] = $"Đã đăng ký {hopLe.Count} sinh viên vào lớp {maLHP}."
                + (hopLe.Count < mssv.Count ? $" Bỏ qua {mssv.Count - hopLe.Count} sinh viên đã đăng ký trước đó." : "");
            return RedirectToAction(nameof(Index), new { maLHP });
        }

        // GET: DangKyHocPhans/Delete?mssv=...&maLHP=...
        public async Task<IActionResult> Delete(string mssv, string maLHP)
        {
            var dangKy = await _context.DangKyHocPhans.AsNoTracking()
                .Include(d => d.LopHocPhan).ThenInclude(l => l.HocPhan)
                .Include(d => d.SinhVien)
                .FirstOrDefaultAsync(d => d.MSSV == mssv && d.MaLHP == maLHP);
            if (dangKy == null) return NotFound();
            ViewData["SoDiemDanh"] = await DemDiemDanh(mssv, maLHP);
            return View(dangKy);
        }

        // POST: DangKyHocPhans/Delete
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string mssv, string maLHP)
        {
            var dangKy = await _context.DangKyHocPhans.FindAsync(mssv, maLHP);   // khóa kép: đúng thứ tự (MSSV, MaLHP)
            if (dangKy == null) return RedirectToAction(nameof(Index), new { maLHP });

            var soDiemDanh = await DemDiemDanh(mssv, maLHP);
            if (soDiemDanh > 0)
            {
                TempData["Loi"] = $"Không thể hủy đăng ký: sinh viên {mssv} đã có {soDiemDanh} bản ghi điểm danh trong lớp {maLHP}.";
                return RedirectToAction(nameof(Index), new { maLHP });
            }

            _context.DangKyHocPhans.Remove(dangKy);
            await _context.SaveChangesAsync();
            TempData["ThanhCong"] = $"Đã hủy đăng ký của {mssv} khỏi lớp {maLHP}.";
            return RedirectToAction(nameof(Index), new { maLHP });
        }

        private Task<int> DemDiemDanh(string mssv, string maLHP) =>
            _context.DiemDanhs.CountAsync(d => d.MSSV == mssv && d.BuoiHoc.LichHoc.MaLHP == maLHP);

        private async Task<SelectList> DsLopHocPhan(string? chon)
        {
            var lops = await _context.LopHocPhans.AsNoTracking().OrderBy(l => l.MaLHP)
                .Select(l => new { l.MaLHP, Ten = l.MaLHP + " – " + l.HocPhan.TenHP })
                .ToListAsync();
            return new SelectList(lops, "MaLHP", "Ten", chon);
        }
    }
}
