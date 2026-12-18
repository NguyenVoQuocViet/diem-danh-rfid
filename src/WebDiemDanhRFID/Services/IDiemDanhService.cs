using WebDiemDanhRFID.Dtos;

namespace WebDiemDanhRFID.Services
{
    public interface IDiemDanhService
    {
        // ESP32

        // Xử lý một lần chạm thẻ gửi lên từ ESP32 (quy tắc mục 6 CLAUDE.md).
        Task<AttendanceResponse> XuLyChamTheAsync(string uid, string deviceId);

        // Theo dõi realtime

        // Các buổi đang mở điểm danh mà người này được xem.
        Task<List<BuoiDangMoDto>> LayBuoiDangMoAsync(NguoiThucHien nguoi);

        // Thông tin buổi + danh sách SV đã chạm / chưa chạm. null nếu không có hoặc không có quyền.
        Task<ChiTietBuoiDto?> LayChiTietBuoiAsync(NguoiThucHien nguoi, int maBuoiHoc);

        Task<bool> CoQuyenVoiBuoiAsync(NguoiThucHien nguoi, int maBuoiHoc);

        // Lịch dạy & mở/đóng điểm danh

        // Lịch dạy của người này trong một ngày, kèm trạng thái buổi học.
        Task<TrangBuoiHocDto> LayLichDayTheoNgayAsync(NguoiThucHien nguoi, DateOnly ngay);

        // Tạo buổi học (chưa mở) cho một lịch vào một ngày — dùng cho học bù.
        Task<KetQuaThaoTac> TaoBuoiAsync(NguoiThucHien nguoi, int maLich, DateOnly ngay);

        // Mở điểm danh; tự tạo buổi nếu chưa có. Chặn mở trùng trên cùng phòng.
        Task<KetQuaThaoTac> MoDiemDanhAsync(NguoiThucHien nguoi, int maLich, DateOnly ngay, TimeOnly? gioMo, int mocDiMuonPhut);

        // Đổi giờ bắt đầu tính / mốc đi muộn; phân loại lại các lượt đã chạm.
        Task<KetQuaThaoTac> CaiGioAsync(NguoiThucHien nguoi, int maBuoiHoc, TimeOnly gioMo, int mocDiMuonPhut);

        // Đóng điểm danh và đánh Vắng cho SV đã đăng ký mà chưa chạm.
        Task<KetQuaThaoTac> DongDiemDanhAsync(NguoiThucHien nguoi, int maBuoiHoc);

        // Xóa buổi học (kèm dữ liệu điểm danh nếu có). Chỉ buổi Đã đóng hoặc Chưa mở.
        Task<KetQuaThaoTac> XoaBuoiHocAsync(NguoiThucHien nguoi, int maBuoiHoc);
    }
}
