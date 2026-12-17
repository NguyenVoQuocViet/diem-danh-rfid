using System.ComponentModel.DataAnnotations;

namespace WebDiemDanhRFID.Models
{
    // Bảng Logs
    public class Log
    {
        [Key]
        [Display(Name = "Mã log")]
        public int MaLog { get; set; }

        [Display(Name = "Loại")]
        public LoaiLog LoaiLog { get; set; }

        [Display(Name = "Thời gian")]
        public DateTime ThoiGian { get; set; }

        // Quét thẻ: kết quả trả về ESP32 (co_mat, di_muon, ngoai_gio, ...)
        // Điểm danh: mo | dong | cai_gio
        [Required, StringLength(30)]
        [Display(Name = "Hành động")]
        public string HanhDong { get; set; } = "";

        [StringLength(300)]
        [Display(Name = "Nội dung")]
        public string? NoiDung { get; set; }

        [StringLength(20)]
        [Display(Name = "Người thực hiện")]
        public string? MaND { get; set; }

        [StringLength(32)]
        [Display(Name = "UID thẻ")]
        public string? Uid { get; set; }

        [StringLength(50)]
        [Display(Name = "Thiết bị")]
        public string? MaTB { get; set; }

        [StringLength(30)]
        [Display(Name = "Phòng")]
        public string? Phong { get; set; }

        [StringLength(20)]
        [Display(Name = "MSSV")]
        public string? MSSV { get; set; }

        [Display(Name = "Buổi học")]
        public int? MaBuoiHoc { get; set; }
    }

    // Giá trị của HanhDong cho log loại DiemDanh
    public static class HanhDongDiemDanh
    {
        public const string Mo = "mo";
        public const string Dong = "dong";
        public const string CaiGio = "cai_gio";

        public static string MoTa(string hanhDong)
        {
            if (hanhDong == Mo) return "Mở điểm danh";
            if (hanhDong == Dong) return "Đóng điểm danh";
            if (hanhDong == CaiGio) return "Cài giờ";
            return hanhDong;
        }
    }
}
