using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Services
{
    // Xem / xóa log (chỉ quản lý). Log được ghi tự động trong DiemDanhService.
    public interface INhatKyService
    {
        // Danh sách log một loại, lọc theo ngày và chuỗi tìm kiếm, có phân trang.
        Task<TrangNhatKyDto> LayDanhSachAsync(LoaiLog loai, DateOnly? ngay, string? tim, int trang);

        // Một log; null nếu không có.
        Task<Log?> LayChiTietAsync(int maLog);

        // Xóa một log. Trả về false nếu không tìm thấy.
        Task<bool> XoaAsync(int maLog);

        // Xóa log cũ hơn 1 năm. Trả về số dòng đã xóa.
        Task<int> XoaLogCuAsync();
    }
}
