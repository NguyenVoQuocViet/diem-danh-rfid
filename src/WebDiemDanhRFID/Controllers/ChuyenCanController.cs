using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // Trang "Chuyên cần của tôi" — chỉ sinh viên, và chỉ xem được của chính mình.
    [Authorize(Roles = "SinhVien")]
    public class ChuyenCanController : Controller
    {
        private readonly IThongKeService _thongKe;

        public ChuyenCanController(IThongKeService thongKe)
        {
            _thongKe = thongKe;
        }

        // GET /ChuyenCan?maLHP=INS360-04
        public async Task<IActionResult> Index(string? maLHP)
        {
            // MSSV lấy từ cookie đăng nhập, KHÔNG lấy từ URL → sinh viên không xem được của người khác
            string? mssv = User.FindFirst(TaiKhoanService.ClaimMSSV)?.Value;
            if (mssv == null)
            {
                return View("KhongCoSinhVien");
            }

            var trang = await _thongKe.LayChuyenCanSinhVienAsync(mssv, maLHP);
            if (trang == null)
            {
                return View("KhongCoSinhVien");
            }
            return View(trang);
        }
    }
}
