using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Dtos
{
    // Trang danh sách log (quản lý)
    public class TrangNhatKyDto
    {
        public List<Log> DanhSach { get; set; } = new List<Log>();

        // Bộ lọc đang chọn
        public LoaiLog Loai { get; set; }
        public DateOnly? Ngay { get; set; }
        public string? Tim { get; set; }   // UID, MSSV, mã thiết bị hoặc mã người dùng

        // Số log mỗi loại (hiện trên 2 tab)
        public int SoLogQuetThe { get; set; }
        public int SoLogDiemDanh { get; set; }

        // Phân trang
        public int Trang { get; set; }
        public int SoTrang { get; set; }
        public int TongSo { get; set; }
    }
}
