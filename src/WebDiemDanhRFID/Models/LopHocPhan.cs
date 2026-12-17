using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    public class LopHocPhan
    {
        [Key]
        [Required, StringLength(30)]
        [Display(Name = "Mã lớp học phần")]
        public string MaLHP { get; set; } = null!;

        [Required, StringLength(20)]
        [Display(Name = "Học phần")]
        public string MaHP { get; set; } = null!;

        [StringLength(10)]
        [Display(Name = "Nhóm")]
        public string? Nhom { get; set; }

        [StringLength(20)]
        [Display(Name = "Giảng viên")]
        public string? MaGV { get; set; }

        [Range(0, 100)]
        [Display(Name = "Ngưỡng vắng tối đa")]
        public int NguongVangToiDa { get; set; } = 3;

        [ForeignKey(nameof(MaHP))]
        [ValidateNever]
        public HocPhan HocPhan { get; set; } = null!;

        [ForeignKey(nameof(MaGV))]
        public NguoiDung? GiangVien { get; set; }

        public ICollection<LichHoc> LichHocs { get; set; } = new List<LichHoc>();

        public ICollection<DangKyHocPhan> DangKyHocPhans { get; set; } = new List<DangKyHocPhan>();
    }
}
