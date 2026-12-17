using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    [Index(nameof(TenDangNhap), IsUnique = true, Name = "UX_NguoiDungs_TenDangNhap")]
    public class NguoiDung
    {
        [Key]
        [Required, StringLength(20)]
        [Display(Name = "Mã người dùng")]
        public string MaND { get; set; } = null!;

        [Required, StringLength(50)]
        [Display(Name = "Tên đăng nhập")]
        public string TenDangNhap { get; set; } = null!;

        [Required, StringLength(256)]
        public string MatKhauHash { get; set; } = null!;

        // Chỉ dùng cho Giảng viên / Quản lý; sinh viên lấy tên từ SinhViens.
        [StringLength(100)]
        [Display(Name = "Họ tên")]
        public string? HoTen { get; set; }

        [Display(Name = "Vai trò")]
        public VaiTro VaiTro { get; set; } = VaiTro.SinhVien;

        [StringLength(20)]
        [Display(Name = "MSSV")]
        public string? MSSV { get; set; }

        [ForeignKey(nameof(MSSV))]
        public SinhVien? SinhVien { get; set; }

        public ICollection<LopHocPhan> LopHocPhans { get; set; } = new List<LopHocPhan>();
    }
}
