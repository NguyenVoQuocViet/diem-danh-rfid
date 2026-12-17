using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace WebDiemDanhRFID.Dtos
{
    // Hợp đồng API với ESP32 (mục 5 CLAUDE.md) — KHÔNG đổi tên trường.
    public class AttendanceRequest
    {
        [Required, StringLength(32)]
        [JsonPropertyName("uid")]
        public string Uid { get; set; } = "";

        [Required, StringLength(50)]
        [JsonPropertyName("deviceId")]
        public string DeviceId { get; set; } = "";
    }

    public class AttendanceResponse
    {
        [JsonPropertyName("ketQua")]
        public string KetQua { get; set; } = "";

        [JsonPropertyName("tenSinhVien")]
        public string TenSinhVien { get; set; } = "";

        [JsonPropertyName("thongBao")]
        public string ThongBao { get; set; } = "";
    }

    // Giá trị hợp lệ của "ketQua"
    public static class KetQuaDiemDanh
    {
        public const string CoMat = "co_mat";
        public const string DiMuon = "di_muon";
        public const string DaDiemDanh = "da_diem_danh";
        public const string NgoaiGio = "ngoai_gio";
        public const string ChuaDangKy = "chua_dang_ky";
        public const string TheLa = "the_la";

        // Mọi giá trị, dùng cho ô lọc ở trang nhật ký chạm thẻ
        public static readonly string[] TatCa = { CoMat, DiMuon, DaDiemDanh, NgoaiGio, ChuaDangKy, TheLa };

        // Tên tiếng Việt để hiển thị
        public static string MoTa(string ketQua)
        {
            if (ketQua == CoMat) return "Có mặt";
            if (ketQua == DiMuon) return "Đi muộn";
            if (ketQua == DaDiemDanh) return "Đã điểm danh";
            if (ketQua == NgoaiGio) return "Ngoài giờ";
            if (ketQua == ChuaDangKy) return "Chưa đăng ký";
            if (ketQua == TheLa) return "Thẻ / thiết bị lạ";
            return ketQua;
        }

        // Class CSS của nhãn: hợp lệ → xanh, cần chú ý → vàng, bị từ chối → đỏ
        public static string LopTag(string ketQua)
        {
            if (ketQua == CoMat) return "tag-ok";
            if (ketQua == DiMuon || ketQua == DaDiemDanh) return "tag-warn";
            if (ketQua == NgoaiGio || ketQua == ChuaDangKy || ketQua == TheLa) return "tag-err";
            return "tag-mute";
        }
    }

    // Dữ liệu đẩy qua SignalR (sự kiện "DiemDanhMoi") xuống trang giảng viên
    public class DiemDanhMoiDto
    {
        public int MaDiemDanh { get; set; }
        public int MaBuoiHoc { get; set; }
        public string MaLHP { get; set; } = "";
        public string MSSV { get; set; } = "";
        public string HoTen { get; set; } = "";
        public string KetQua { get; set; } = "";      // co_mat | di_muon
        public DateTime ThoiGianCham { get; set; }
        public string? MaTB { get; set; }
        public string? Phong { get; set; }
    }
}
