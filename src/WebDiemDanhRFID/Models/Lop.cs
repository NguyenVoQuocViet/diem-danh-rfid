using System.ComponentModel.DataAnnotations;

namespace WebDiemDanhRFID.Models
{
    // Lớp sinh hoạt
    public class Lop
    {
        [Key]
        [Required, StringLength(30)]
        [Display(Name = "Mã lớp")]
        public string MaLop { get; set; } = null!;

        [StringLength(50)]
        [Display(Name = "Ngành")]
        public string? Nganh { get; set; }

        [StringLength(10)]
        [Display(Name = "Khóa")]
        public string? Khoa { get; set; }

        public ICollection<SinhVien> SinhViens { get; set; } = new List<SinhVien>();
    }
}
