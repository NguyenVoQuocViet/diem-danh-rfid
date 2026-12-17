using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // Thống kê chuyên cần theo lớp học phần + xuất Excel / PDF.
    [Authorize(Roles = "GiangVien,QuanLy")]
    public class ThongKeController : Controller
    {
        private readonly IThongKeService _thongKe;
        private readonly IXuatBaoCaoService _xuatBaoCao;

        public ThongKeController(IThongKeService thongKe, IXuatBaoCaoService xuatBaoCao)
        {
            _thongKe = thongKe;
            _xuatBaoCao = xuatBaoCao;
        }

        // GET /ThongKe — danh sách lớp + biểu đồ % chuyên cần từng lớp
        public async Task<IActionResult> Index()
        {
            var danhSach = await _thongKe.LayThongKeCacLopAsync(User.LayNguoiThucHien());
            return View(danhSach);
        }

        // GET /ThongKe/ChiTiet?maLHP=INS360-04
        public async Task<IActionResult> ChiTiet(string? maLHP)
        {
            var duLieu = await _thongKe.LayThongKeChiTietAsync(User.LayNguoiThucHien(), maLHP, false);
            if (duLieu == null)
            {
                return KhongTimThayLop();
            }
            return View(duLieu);
        }

        // GET /ThongKe/XuatExcel?maLHP=INS360-04
        public async Task<IActionResult> XuatExcel(string? maLHP)
        {
            var duLieu = await _thongKe.LayThongKeChiTietAsync(User.LayNguoiThucHien(), maLHP, true);
            if (duLieu == null)
            {
                return KhongTimThayLop();
            }

            byte[] file = _xuatBaoCao.TaoFileExcel(duLieu);
            string tenFile = "DiemDanh_" + duLieu.Lop.MaLHP + "_" + GioVietNam.HomNay().ToString("yyyyMMdd") + ".xlsx";
            return File(file, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", tenFile);
        }

        // GET /ThongKe/XuatPdf?maLHP=INS360-04
        public async Task<IActionResult> XuatPdf(string? maLHP)
        {
            var duLieu = await _thongKe.LayThongKeChiTietAsync(User.LayNguoiThucHien(), maLHP, false);
            if (duLieu == null)
            {
                return KhongTimThayLop();
            }

            byte[] file = _xuatBaoCao.TaoFilePdf(duLieu);
            string tenFile = "DiemDanh_" + duLieu.Lop.MaLHP + "_" + GioVietNam.HomNay().ToString("yyyyMMdd") + ".pdf";
            return File(file, "application/pdf", tenFile);
        }

        // Lớp không tồn tại, hoặc giảng viên mở lớp không phải của mình
        private IActionResult KhongTimThayLop()
        {
            TempData["Loi"] = "Không tìm thấy lớp học phần, hoặc bạn không phụ trách lớp này.";
            return RedirectToAction(nameof(Index));
        }
    }
}
