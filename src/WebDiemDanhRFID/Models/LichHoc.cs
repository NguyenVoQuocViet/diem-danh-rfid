using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    [Index(nameof(MaLHP), nameof(Thu), nameof(TietBatDau), IsUnique = true, Name = "UQ_LichHocs")]
    public class LichHoc
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Display(Name = "Mã lịch")]
        public int MaLich { get; set; }

        [Required, StringLength(30)]
        [Display(Name = "Lớp học phần")]
        public string MaLHP { get; set; } = null!;

        // 2..7 = Thứ 2..Thứ 7, 8 = Chủ nhật (CHECK trong DB cho phép 2..8)
        [Range(2, 8)]
        [Display(Name = "Thứ")]
        public int Thu { get; set; }

        [Display(Name = "Tiết bắt đầu")]
        public int TietBatDau { get; set; }

        [Display(Name = "Tiết kết thúc")]
        public int TietKetThuc { get; set; }

        [StringLength(30)]
        [Display(Name = "Phòng")]
        public string? Phong { get; set; }

        [ForeignKey(nameof(MaLHP))]
        [ValidateNever]
        public LopHocPhan LopHocPhan { get; set; } = null!;

        [ForeignKey(nameof(TietBatDau))]
        [InverseProperty(nameof(Tiet.LichHocBatDaus))]
        [ValidateNever]
        public Tiet TietBatDauNav { get; set; } = null!;

        [ForeignKey(nameof(TietKetThuc))]
        [InverseProperty(nameof(Tiet.LichHocKetThucs))]
        [ValidateNever]
        public Tiet TietKetThucNav { get; set; } = null!;

        public ICollection<BuoiHoc> BuoiHocs { get; set; } = new List<BuoiHoc>();
    }
}
