using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    [Index(nameof(UidThe), IsUnique = true, Name = "UX_SinhViens_UidThe")]
    public class SinhVien
    {
        [Key]
        [Required, StringLength(20)]
        [Display(Name = "MSSV")]
        public string MSSV { get; set; } = null!;

        [Required, StringLength(100)]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; } = null!;

        [StringLength(30)]
        [Display(Name = "Lớp")]
        public string? MaLop { get; set; }

        [StringLength(32)]
        [Display(Name = "UID thẻ")]
        public string? UidThe { get; set; }

        [StringLength(100), EmailAddress]
        [Display(Name = "Email")]
        public string? Email { get; set; }

        [ForeignKey(nameof(MaLop))]
        public Lop? Lop { get; set; }

        public ICollection<NguoiDung> TaiKhoans { get; set; } = new List<NguoiDung>();

        public ICollection<DangKyHocPhan> DangKyHocPhans { get; set; } = new List<DangKyHocPhan>();

        public ICollection<DiemDanh> DiemDanhs { get; set; } = new List<DiemDanh>();
    }
}
