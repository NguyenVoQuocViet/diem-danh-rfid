using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Dtos
{
    // Dữ liệu cho trang "Chuyên cần của tôi" (sinh viên)
    public class TrangChuyenCanDto
    {
        public string MSSV { get; set; } = "";
        public string HoTen { get; set; } = "";
        public string MaLop { get; set; } = "";

        // Chuyên cần theo từng lớp học phần
        public List<ChuyenCanLopHocPhan> DanhSachLop { get; set; } = new List<ChuyenCanLopHocPhan>();

        // Lịch sử các buổi học (đã lọc theo lớp nếu có chọn)
        public List<LichSuDiemDanh> LichSu { get; set; } = new List<LichSuDiemDanh>();

        // Lớp học phần đang lọc lịch sử; null = tất cả
        public string? MaLHPDangLoc { get; set; }
    }
}
