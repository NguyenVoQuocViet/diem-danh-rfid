using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Models;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // CRUD sinh viên + gán UID thẻ
    [Authorize(Roles = "QuanLy")]
    public class SinhViensController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ITheLaGanDay _theLa;

        public SinhViensController(AppDbContext context, ITheLaGanDay theLa)
        {
            _context = context;
            _theLa = theLa;
        }

        // GET: SinhViens?q=...&chuaCoThe=true
        public async Task<IActionResult> Index(string? q, bool chuaCoThe = false)
        {
            var ds = _context.SinhViens.AsNoTracking().Include(s => s.Lop).AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                ds = ds.Where(s => s.MSSV.Contains(q) || s.HoTen.Contains(q) || (s.UidThe != null && s.UidThe.Contains(q)));
            }
            if (chuaCoThe) ds = ds.Where(s => s.UidThe == null);

            ViewData["q"] = q;
            ViewData["ChuaCoThe"] = chuaCoThe;
            return View(await ds.OrderBy(s => s.MSSV).ToListAsync());
        }

        // GET: SinhViens/Details/5
        public async Task<IActionResult> Details(string id)
        {
            var sinhVien = await _context.SinhViens.AsNoTracking()
                .Include(s => s.Lop)
                .Include(s => s.DangKyHocPhans).ThenInclude(d => d.LopHocPhan).ThenInclude(l => l.HocPhan)
                .FirstOrDefaultAsync(m => m.MSSV == id);
            if (sinhVien == null) return NotFound();
            return View(sinhVien);
        }

        // GET: SinhViens/Create
        public async Task<IActionResult> Create()
        {
            await NapDuLieuForm(null);
            return View();
        }

        // POST: SinhViens/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("MSSV,HoTen,MaLop,UidThe,Email")] SinhVien sinhVien)
        {
            sinhVien.MSSV = sinhVien.MSSV?.Trim() ?? "";
            ChuanHoa(sinhVien);
            if (await _context.SinhViens.AnyAsync(s => s.MSSV == sinhVien.MSSV))
                ModelState.AddModelError(nameof(SinhVien.MSSV), "MSSV đã tồn tại.");
            await KiemTraUid(sinhVien);

            if (ModelState.IsValid)
            {
                _context.Add(sinhVien);
                await _context.SaveChangesAsync();
                TempData["ThanhCong"] = $"Đã thêm sinh viên {sinhVien.MSSV} – {sinhVien.HoTen}.";
                return RedirectToAction(nameof(Index));
            }
            await NapDuLieuForm(sinhVien.MaLop);
            return View(sinhVien);
        }

        // GET: SinhViens/Edit/5
        public async Task<IActionResult> Edit(string id)
        {
            var sinhVien = await _context.SinhViens.FindAsync(id);
            if (sinhVien == null) return NotFound();
            await NapDuLieuForm(sinhVien.MaLop);
            return View(sinhVien);
        }

        // POST: SinhViens/Edit/5 — MSSV (khóa chính) không đổi được
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, [Bind("MSSV,HoTen,MaLop,UidThe,Email")] SinhVien sinhVien)
        {
            if (id != sinhVien.MSSV) return NotFound();
            ChuanHoa(sinhVien);
            await KiemTraUid(sinhVien);

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(sinhVien);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!await _context.SinhViens.AnyAsync(e => e.MSSV == sinhVien.MSSV)) return NotFound();
                    throw;
                }
                catch (DbUpdateException ex) when (ex.LaTrungKhoa())
                {
                    // Hai người gán cùng một thẻ gần như cùng lúc: unique UidThe trong DB chặn
                    ModelState.AddModelError(nameof(SinhVien.UidThe), "UID thẻ đã được gán cho sinh viên khác.");
                    await NapDuLieuForm(sinhVien.MaLop);
                    return View(sinhVien);
                }
                TempData["ThanhCong"] = $"Đã cập nhật sinh viên {sinhVien.MSSV}.";
                return RedirectToAction(nameof(Index));
            }
            await NapDuLieuForm(sinhVien.MaLop);
            return View(sinhVien);
        }

        // GET: SinhViens/Delete/5
        public async Task<IActionResult> Delete(string id)
        {
            var sinhVien = await _context.SinhViens.AsNoTracking()
                .Include(s => s.Lop)
                .FirstOrDefaultAsync(m => m.MSSV == id);
            if (sinhVien == null) return NotFound();
            ViewData["LyDoKhongXoa"] = await LyDoKhongXoa(id);
            return View(sinhVien);
        }

        // POST: SinhViens/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var sinhVien = await _context.SinhViens.FindAsync(id);
            if (sinhVien == null) return RedirectToAction(nameof(Index));

            var lyDo = await LyDoKhongXoa(id);
            if (lyDo != null)
            {
                TempData["Loi"] = $"Không thể xóa sinh viên {id}: {lyDo}.";
                return RedirectToAction(nameof(Index));
            }

            _context.SinhViens.Remove(sinhVien);
            await _context.SaveChangesAsync();
            TempData["ThanhCong"] = $"Đã xóa sinh viên {id}.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- hỗ trợ ----------

        private static void ChuanHoa(SinhVien sv)
        {
            sv.HoTen = sv.HoTen?.Trim() ?? "";
            // UID lưu dạng HEX in hoa, không khoảng trắng / dấu ':' — giống chuỗi ESP32 gửi lên
            sv.UidThe = string.IsNullOrWhiteSpace(sv.UidThe)
                ? null
                : sv.UidThe.Replace(" ", "").Replace(":", "").Replace("-", "").ToUpperInvariant();
            sv.Email = string.IsNullOrWhiteSpace(sv.Email) ? null : sv.Email.Trim();
            sv.MaLop = string.IsNullOrWhiteSpace(sv.MaLop) ? null : sv.MaLop;
        }

        private async Task KiemTraUid(SinhVien sv)
        {
            if (sv.UidThe == null) return;
            if (!System.Text.RegularExpressions.Regex.IsMatch(sv.UidThe, "^[0-9A-F]{8,20}$"))
            {
                ModelState.AddModelError(nameof(SinhVien.UidThe), "UID phải là mã HEX (0-9, A-F), 8–20 ký tự, ví dụ A1B2C3D4.");
                return;
            }
            var nguoiKhac = await _context.SinhViens.AsNoTracking()
                .Where(s => s.UidThe == sv.UidThe && s.MSSV != sv.MSSV)
                .Select(s => s.MSSV + " – " + s.HoTen)
                .FirstOrDefaultAsync();
            if (nguoiKhac != null)
                ModelState.AddModelError(nameof(SinhVien.UidThe), $"UID này đang được gán cho {nguoiKhac}.");
        }

        private async Task NapDuLieuForm(string? maLop)
        {
            var lops = await _context.Lops.AsNoTracking().OrderBy(l => l.MaLop)
                .Select(l => new { l.MaLop, Ten = l.MaLop + (l.Nganh != null ? " – " + l.Nganh : "") })
                .ToListAsync();
            ViewData["MaLop"] = new SelectList(lops, "MaLop", "Ten", maLop);

            // Thẻ lạ vừa chạm đầu đọc mà chưa gán cho ai
            var daGan = await _context.SinhViens.Where(s => s.UidThe != null).Select(s => s.UidThe!).ToListAsync();
            ViewData["TheLa"] = _theLa.LayDanhSach().Where(t => !daGan.Contains(t.Uid)).ToList();
        }

        private async Task<string?> LyDoKhongXoa(string mssv)
        {
            var dk = await _context.DangKyHocPhans.CountAsync(d => d.MSSV == mssv);
            var dd = await _context.DiemDanhs.CountAsync(d => d.MSSV == mssv);
            var tk = await _context.NguoiDungs.CountAsync(n => n.MSSV == mssv);
            // Nếu có bất kỳ mối quan hệ nào với các bảng khác, không cho phép xóa
            var lyDo = new List<string>();
            if (dk > 0) lyDo.Add($"{dk} đăng ký học phần");
            if (dd > 0) lyDo.Add($"{dd} bản ghi điểm danh");
            if (tk > 0) lyDo.Add("có tài khoản đăng nhập");
            return lyDo.Count == 0 ? null : "còn " + string.Join(", ", lyDo);
        }
    }
}
