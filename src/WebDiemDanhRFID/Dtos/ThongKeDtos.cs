using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Dtos
{
    // Dữ liệu trang thống kê chi tiết một lớp học phần (dùng cho cả xuất Excel / PDF)
    public class ThongKeChiTietDto
    {
        public ThongKeLopHocPhan Lop { get; set; } = new ThongKeLopHocPhan();
        public List<ThongKeSinhVien> SinhViens { get; set; } = new List<ThongKeSinhVien>();
        public List<ThongKeBuoiHoc> BuoiHocs { get; set; } = new List<ThongKeBuoiHoc>();

        // Chỉ nạp khi xuất Excel (bảng sinh viên × buổi)
        public List<DiemDanhChiTiet> ChiTiet { get; set; } = new List<DiemDanhChiTiet>();
    }
}
