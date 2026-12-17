using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Dtos
{
    // Một dòng trong danh sách buổi đang mở (trang /DiemDanh)
    public class BuoiDangMoDto
    {
        public int MaBuoiHoc { get; set; }
        public string MaLHP { get; set; } = "";
        public string TenHP { get; set; } = "";
        public string? Nhom { get; set; }
        public string? GiangVien { get; set; }
        public string? Phong { get; set; }
        public DateOnly Ngay { get; set; }
        public DateTime? NgayMo { get; set; }
        public int MocDiMuonPhut { get; set; }
        public int SiSo { get; set; }
        public int DaCham { get; set; }
    }

    // Thông tin đầy đủ một buổi + danh sách SV (trang /DiemDanh/TrucTiep/{id} và JSON /DiemDanh/DuLieu/{id})
    public class ChiTietBuoiDto
    {
        public int MaBuoiHoc { get; set; }
        public string MaLHP { get; set; } = "";
        public string TenHP { get; set; } = "";
        public string? Nhom { get; set; }
        public string? GiangVien { get; set; }
        public string? Phong { get; set; }
        public DateOnly Ngay { get; set; }
        public string TietHoc { get; set; } = "";     // "07:00 – 09:40 (tiết 1–3)"
        public DateTime? NgayMo { get; set; }
        public DateTime? NgayDong { get; set; }
        public int MocDiMuonPhut { get; set; }
        public TrangThaiBuoiHoc TrangThai { get; set; }
        public int SiSo { get; set; }

        // SV đã chạm thẻ (mới nhất trước); cùng dạng với sự kiện SignalR "DiemDanhMoi"
        public List<DiemDanhMoiDto> DaCham { get; set; } = new();

        // SV đã đăng ký nhưng chưa chạm (hoặc bị đánh Vắng khi đóng)
        public List<SinhVienRutGonDto> ChuaCham { get; set; } = new();
    }

    public class SinhVienRutGonDto
    {
        public string MSSV { get; set; } = "";
        public string HoTen { get; set; } = "";
    }
}

namespace WebDiemDanhRFID.Dtos
{
    // Một lịch dạy trong ngày được chọn + trạng thái buổi học (nếu đã tạo)
    public class LichDayTrongNgayDto
    {
        public int MaLich { get; set; }
        public string MaLHP { get; set; } = "";
        public string TenHP { get; set; } = "";
        public string? Nhom { get; set; }
        public string? GiangVien { get; set; }
        public int Thu { get; set; }
        public int TietBatDau { get; set; }
        public int TietKetThuc { get; set; }
        public TimeOnly GioBatDau { get; set; }
        public TimeOnly GioKetThuc { get; set; }
        public string? Phong { get; set; }
        public int SiSo { get; set; }
        public bool HocBu { get; set; }               // buổi tạo ngoài thứ của lịch

        // Buổi học của ngày này (null = chưa tạo)
        public int? MaBuoiHoc { get; set; }
        public WebDiemDanhRFID.Models.TrangThaiBuoiHoc? TrangThai { get; set; }
        public DateTime? NgayMo { get; set; }
        public DateTime? NgayDong { get; set; }
        public int MocDiMuonPhut { get; set; } = 10;
        public int DaCham { get; set; }
        public int Vang { get; set; }
    }

    // Dùng cho ô chọn lịch khi tạo buổi học bù
    public class LichRutGonDto
    {
        public int MaLich { get; set; }
        public string MoTa { get; set; } = "";       // "INS360-04 · Thứ 3 · tiết 1–3 · G3.103"
    }

    public class TrangBuoiHocDto
    {
        public DateOnly Ngay { get; set; }
        public DateOnly HomNay { get; set; }
        public List<LichDayTrongNgayDto> LichTrongNgay { get; set; } = new();
        public List<LichRutGonDto> TatCaLich { get; set; } = new();
    }
}
