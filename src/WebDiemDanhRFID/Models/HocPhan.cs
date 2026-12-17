using System.ComponentModel.DataAnnotations;

namespace WebDiemDanhRFID.Models
{
    public class HocPhan
    {
        [Key]
        [Required, StringLength(20)]
        [Display(Name = "Mã học phần")]
        public string MaHP { get; set; } = null!;

        [Required, StringLength(100)]
        [Display(Name = "Tên học phần")]
        public string TenHP { get; set; } = null!;

        [Range(0, 20)]
        [Display(Name = "Số tín chỉ")]
        public int? SoTinChi { get; set; }

        public ICollection<LopHocPhan> LopHocPhans { get; set; } = new List<LopHocPhan>();
    }
}
