using WebDiemDanhRFID.Dtos;

namespace WebDiemDanhRFID.Services
{
    // Xuất danh sách điểm danh của một lớp học phần ra file.
    // Dữ liệu lấy sẵn từ IThongKeService; service này chỉ lo trình bày file.
    public interface IXuatBaoCaoService
    {
        // File Excel (.xlsx): sheet "Tổng hợp" + sheet "Điểm danh" (sinh viên × buổi)
        byte[] TaoFileExcel(ThongKeChiTietDto duLieu);

        // File PDF: bảng tổng hợp chuyên cần từng sinh viên
        byte[] TaoFilePdf(ThongKeChiTietDto duLieu);
    }
}
