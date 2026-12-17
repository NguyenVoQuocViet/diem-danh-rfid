using System.ComponentModel.DataAnnotations;

namespace WebDiemDanhRFID.Models
{
    public class ThietBi
    {
        // = deviceId mà ESP32 gửi lên
        [Key]
        [Required, StringLength(50)]
        [Display(Name = "Mã thiết bị")]
        public string MaTB { get; set; } = null!;

        [StringLength(30)]
        [Display(Name = "Phòng")]
        public string? Phong { get; set; }

        [Display(Name = "Đang hoạt động")]
        public bool DangHoatDong { get; set; } = true;

        [Display(Name = "Lần kết nối cuối")]
        public DateTime? LanKetNoiCuoi { get; set; }

        public ICollection<DiemDanh> DiemDanhs { get; set; } = new List<DiemDanh>();
    }
}
