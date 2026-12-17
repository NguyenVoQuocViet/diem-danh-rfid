using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    // N-N SinhVien <-> LopHocPhan; PK (MSSV, MaLHP)
    [PrimaryKey(nameof(MSSV), nameof(MaLHP))]
    public class DangKyHocPhan
    {
        [Required, StringLength(20)]
        [Display(Name = "MSSV")]
        public string MSSV { get; set; } = null!;

        [Required, StringLength(30)]
        [Display(Name = "Lớp học phần")]
        public string MaLHP { get; set; } = null!;

        [Display(Name = "Ngày đăng ký")]
        public DateOnly? NgayDangKy { get; set; }

        [ForeignKey(nameof(MSSV))]
        [ValidateNever]
        public SinhVien SinhVien { get; set; } = null!;

        [ForeignKey(nameof(MaLHP))]
        [ValidateNever]
        public LopHocPhan LopHocPhan { get; set; } = null!;
    }
}
