using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Services
{
    public interface IThongKeService
    {
        // Trang chuyên cần của một sinh viên: % chuyên cần theo lớp học phần + lịch sử buổi.
        Task<TrangChuyenCanDto?> LayChuyenCanSinhVienAsync(string mssv, string? maLHP);

        // Tổng hợp chuyên cần các lớp học phần: giảng viên chỉ thấy lớp của mình, quản lý thấy tất cả.
        Task<List<ThongKeLopHocPhan>> LayThongKeCacLopAsync(NguoiThucHien nguoi);

        // Thống kê chi tiết một lớp. Trả về null nếu lớp không tồn tại hoặc người dùng không có quyền.
        Task<ThongKeChiTietDto?> LayThongKeChiTietAsync(NguoiThucHien nguoi, string? maLHP, bool coChiTiet);
    }
}
