using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Models;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // CRUD lịch học: thứ / tiết / phòng (scaffolding + tùy biến). Chỉ Quản lý.
    [Authorize(Roles = "QuanLy")]
    public class LichHocsController : Controller
    {
        private readonly AppDbContext _context;

        public LichHocsController(AppDbContext context)
        {
            _context = context;
        }

        // GET: LichHocs?maLHP=...
        public async Task<IActionResult> Index(string? maLHP)
        {
            var ds = _context.LichHocs.AsNoTracking()
                .Include(l => l.LopHocPhan).ThenInclude(x => x.HocPhan)
                .Include(l => l.TietBatDauNav)
                .Include(l => l.TietKetThucNav)
                .AsQueryable();
            if (!string.IsNullOrEmpty(maLHP)) ds = ds.Where(l => l.MaLHP == maLHP);

            ViewData["MaLHP"] = new SelectList(await _context.LopHocPhans.OrderBy(l => l.MaLHP).Select(l => l.MaLHP).ToListAsync(), maLHP);
            ViewData["LocMaLHP"] = maLHP;
            return View(await ds.OrderBy(l => l.Thu).ThenBy(l => l.TietBatDau).ThenBy(l => l.Phong).ToListAsync());
        }

        // GET: LichHocs/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var lichHoc = await _context.LichHocs.AsNoTracking()
                .Include(l => l.LopHocPhan).ThenInclude(x => x.HocPhan)
                .Include(l => l.LopHocPhan).ThenInclude(x => x.GiangVien)
                .Include(l => l.TietBatDauNav)
                .Include(l => l.TietKetThucNav)
                .Include(l => l.BuoiHocs.OrderByDescending(b => b.Ngay))
                .FirstOrDefaultAsync(m => m.MaLich == id);
            if (lichHoc == null) return NotFound();
            return View(lichHoc);
        }

        // GET: LichHocs/Create?maLHP=...
        public async Task<IActionResult> Create(string? maLHP)
        {
            var lich = new LichHoc { MaLHP = maLHP ?? "", Thu = 2, TietBatDau = 1, TietKetThuc = 3 };
            await NapDuLieuForm(lich);
            return View(lich);
        }

        // POST: LichHocs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MaLHP,Thu,TietBatDau,TietKetThuc,Phong")] LichHoc lichHoc)
        {
            lichHoc.Phong = string.IsNullOrWhiteSpace(lichHoc.Phong) ? null : lichHoc.Phong.Trim().ToUpperInvariant();
            await KiemTra(lichHoc);

            if (ModelState.IsValid)
            {
                _context.Add(lichHoc);
                await _context.SaveChangesAsync();
                TempData["ThanhCong"] = $"Đã thêm lịch {GioVietNam.TenThu(lichHoc.Thu)}, tiết {lichHoc.TietBatDau}–{lichHoc.TietKetThuc} cho {lichHoc.MaLHP}.";
                return RedirectToAction(nameof(Index), new { maLHP = lichHoc.MaLHP });
            }
            await NapDuLieuForm(lichHoc);
            return View(lichHoc);
        }

        // GET: LichHocs/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var lichHoc = await _context.LichHocs.FindAsync(id);
            if (lichHoc == null) return NotFound();
            await NapDuLieuForm(lichHoc);
            return View(lichHoc);
        }

        // POST: LichHocs/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("MaLich,MaLHP,Thu,TietBatDau,TietKetThuc,Phong")] LichHoc lichHoc)
        {
            if (id != lichHoc.MaLich) return NotFound();
            lichHoc.Phong = string.IsNullOrWhiteSpace(lichHoc.Phong) ? null : lichHoc.Phong.Trim().ToUpperInvariant();
            await KiemTra(lichHoc);

            // Đổi phòng khi đang mở điểm danh sẽ làm thiết bị không còn khớp phòng
            if (await _context.BuoiHocs.AnyAsync(b => b.MaLich == id && b.TrangThai == TrangThaiBuoiHoc.DangMo))
                ModelState.AddModelError("", "Lịch này đang có buổi mở điểm danh. Hãy đóng điểm danh trước khi sửa.");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(lichHoc);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.LichHocs.AnyAsync(e => e.MaLich == lichHoc.MaLich)) return NotFound();
                    throw;
                }
                TempData["ThanhCong"] = "Đã cập nhật lịch học.";
                return RedirectToAction(nameof(Index), new { maLHP = lichHoc.MaLHP });
            }
            await NapDuLieuForm(lichHoc);
            return View(lichHoc);
        }

        // GET: LichHocs/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var lichHoc = await _context.LichHocs.AsNoTracking()
                .Include(l => l.LopHocPhan).ThenInclude(x => x.HocPhan)
                .Include(l => l.TietBatDauNav)
                .Include(l => l.TietKetThucNav)
                .FirstOrDefaultAsync(m => m.MaLich == id);
            if (lichHoc == null) return NotFound();
            ViewData["SoBuoi"] = await _context.BuoiHocs.CountAsync(b => b.MaLich == id);
            return View(lichHoc);
        }

        // POST: LichHocs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var lichHoc = await _context.LichHocs.FindAsync(id);
            if (lichHoc == null) return RedirectToAction(nameof(Index));

            var soBuoi = await _context.BuoiHocs.CountAsync(b => b.MaLich == id);
            if (soBuoi > 0)
            {
                TempData["Loi"] = $"Không thể xóa lịch này: đã có {soBuoi} buổi học (kèm dữ liệu điểm danh) gắn với lịch.";
                return RedirectToAction(nameof(Index), new { maLHP = lichHoc.MaLHP });
            }

            _context.LichHocs.Remove(lichHoc);
            await _context.SaveChangesAsync();
            TempData["ThanhCong"] = "Đã xóa lịch học.";
            return RedirectToAction(nameof(Index), new { maLHP = lichHoc.MaLHP });
        }

        // ---------- hỗ trợ ----------

        private async Task KiemTra(LichHoc l)
        {
            if (l.TietKetThuc < l.TietBatDau)
                ModelState.AddModelError(nameof(LichHoc.TietKetThuc), "Tiết kết thúc phải sau hoặc bằng tiết bắt đầu.");

            if (await _context.LichHocs.AnyAsync(x => x.MaLich != l.MaLich && x.MaLHP == l.MaLHP
                                                   && x.Thu == l.Thu && x.TietBatDau == l.TietBatDau))
                ModelState.AddModelError("", "Lớp học phần này đã có lịch cùng thứ và cùng tiết bắt đầu.");

            // Hai lớp cùng phòng, cùng thứ, tiết chồng nhau → thiết bị phòng đó không phân biệt được
            if (l.Phong != null)
            {
                var trung = await _context.LichHocs.AsNoTracking()
                    .Where(x => x.MaLich != l.MaLich && x.Phong == l.Phong && x.Thu == l.Thu
                             && x.TietBatDau <= l.TietKetThuc && l.TietBatDau <= x.TietKetThuc)
                    .Select(x => new { x.MaLHP, x.TietBatDau, x.TietKetThuc })
                    .FirstOrDefaultAsync();
                if (trung != null)
                    ModelState.AddModelError(nameof(LichHoc.Phong),
                        $"Phòng {l.Phong} đã có lớp {trung.MaLHP} học {GioVietNam.TenThu(l.Thu)}, tiết {trung.TietBatDau}–{trung.TietKetThuc}.");
            }
        }

        private async Task NapDuLieuForm(LichHoc l)
        {
            var lops = await _context.LopHocPhans.AsNoTracking().OrderBy(x => x.MaLHP)
                .Select(x => new { x.MaLHP, Ten = x.MaLHP + " – " + x.HocPhan.TenHP })
                .ToListAsync();
            ViewData["MaLHP"] = new SelectList(lops, "MaLHP", "Ten", l.MaLHP);

            ViewData["Thu"] = new SelectList(Enumerable.Range(2, 7)
                .Select(t => new { Thu = t, Ten = GioVietNam.TenThu(t) }), "Thu", "Ten", l.Thu);

            var tiets = await _context.Tiets.AsNoTracking().OrderBy(t => t.SoTiet).ToListAsync();
            ViewData["TietBatDau"] = new SelectList(tiets.Select(t => new { t.SoTiet, Ten = $"Tiết {t.SoTiet} ({t.GioBatDau:HH:mm})" }), "SoTiet", "Ten", l.TietBatDau);
            ViewData["TietKetThuc"] = new SelectList(tiets.Select(t => new { t.SoTiet, Ten = $"Tiết {t.SoTiet} (đến {t.GioKetThuc:HH:mm})" }), "SoTiet", "Ten", l.TietKetThuc);

            // Gợi ý phòng: các phòng đã có thiết bị đọc thẻ
            ViewData["DsPhong"] = await _context.ThietBis.AsNoTracking()
                .Where(t => t.Phong != null).OrderBy(t => t.Phong).Select(t => t.Phong!).Distinct().ToListAsync();
        }
    }
}
