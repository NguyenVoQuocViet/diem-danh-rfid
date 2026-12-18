using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // Giảng viên: chọn buổi học từ lịch dạy, mở/đóng & cài giờ điểm danh.
    // Nghiệp vụ + kiểm tra quyền nằm trong DiemDanhService; controller chỉ nhận request.
    [Authorize(Roles = "GiangVien,QuanLy")]
    public class BuoiHocController : Controller
    {
        private readonly IDiemDanhService _diemDanhService;

        public BuoiHocController(IDiemDanhService diemDanhService)
        {
            _diemDanhService = diemDanhService;
        }

        // GET /BuoiHoc?ngay=2026-12-15 — lịch dạy trong ngày (mặc định hôm nay)
        public async Task<IActionResult> Index(DateOnly? ngay)
        {
            var trang = await _diemDanhService.LayLichDayTheoNgayAsync(
                User.LayNguoiThucHien(), ngay ?? GioVietNam.HomNay());
            return View(trang);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> MoDiemDanh(int maLich, DateOnly ngay, TimeOnly? gioMo, int mocDiMuonPhut)
        {
            var kq = await _diemDanhService.MoDiemDanhAsync(User.LayNguoiThucHien(), maLich, ngay, gioMo, mocDiMuonPhut);
            BaoKetQua(kq);
            return kq.ThanhCong && kq.MaBuoiHoc.HasValue
                ? RedirectToAction("TrucTiep", "DiemDanh", new { id = kq.MaBuoiHoc })
                : RedirectToAction(nameof(Index), new { ngay = ngay.ToString("yyyy-MM-dd") });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CaiGio(int maBuoiHoc, TimeOnly gioMo, int mocDiMuonPhut, string? quayLai)
        {
            var kq = await _diemDanhService.CaiGioAsync(User.LayNguoiThucHien(), maBuoiHoc, gioMo, mocDiMuonPhut);
            BaoKetQua(kq);
            return QuayLai(quayLai);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DongDiemDanh(int maBuoiHoc, string? quayLai)
        {
            var kq = await _diemDanhService.DongDiemDanhAsync(User.LayNguoiThucHien(), maBuoiHoc);
            BaoKetQua(kq);
            return QuayLai(quayLai);
        }

        // Tạo buổi học bù: chọn một lịch dạy bất kỳ + ngày
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> TaoBuoi(int maLich, DateOnly ngay)
        {
            var kq = await _diemDanhService.TaoBuoiAsync(User.LayNguoiThucHien(), maLich, ngay);
            BaoKetQua(kq);
            return RedirectToAction(nameof(Index), new { ngay = ngay.ToString("yyyy-MM-dd") });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> XoaBuoiHoc(int maBuoiHoc, string? quayLai)
        {
            var kq = await _diemDanhService.XoaBuoiHocAsync(User.LayNguoiThucHien(), maBuoiHoc);
            BaoKetQua(kq);
            return QuayLai(quayLai);
        }

        private void BaoKetQua(KetQuaThaoTac kq)
        {
            TempData[kq.ThanhCong ? "ThanhCong" : "Loi"] = kq.ThongBao;
        }

        private IActionResult QuayLai(string? quayLai) =>
            !string.IsNullOrEmpty(quayLai) && Url.IsLocalUrl(quayLai)
                ? LocalRedirect(quayLai)
                : RedirectToAction(nameof(Index));
    }
}
