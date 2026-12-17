using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // Trang giảng viên: theo dõi điểm danh realtime.
    // GV chỉ thấy buổi của lớp mình phụ trách (lọc trong DiemDanhService); QL thấy tất cả.
    [Authorize(Roles = "GiangVien,QuanLy")]
    public class DiemDanhController : Controller
    {
        private readonly IDiemDanhService _diemDanhService;

        public DiemDanhController(IDiemDanhService diemDanhService)
        {
            _diemDanhService = diemDanhService;
        }

        // GET /DiemDanh — các buổi đang mở điểm danh
        public async Task<IActionResult> Index()
        {
            var dsBuoi = await _diemDanhService.LayBuoiDangMoAsync(User.LayNguoiThucHien());
            return View(dsBuoi);
        }

        // GET /DiemDanh/TrucTiep/5 — màn hình realtime của một buổi
        public async Task<IActionResult> TrucTiep(int id)
        {
            var buoi = await _diemDanhService.LayChiTietBuoiAsync(User.LayNguoiThucHien(), id);
            if (buoi == null) return NotFound();
            return View(buoi);
        }

        // GET /DiemDanh/DuLieu/5 — JSON danh sách; trang gọi lại khi SignalR kết nối lại
        public async Task<IActionResult> DuLieu(int id)
        {
            var buoi = await _diemDanhService.LayChiTietBuoiAsync(User.LayNguoiThucHien(), id);
            if (buoi == null) return NotFound();
            return Json(buoi);
        }
    }
}
