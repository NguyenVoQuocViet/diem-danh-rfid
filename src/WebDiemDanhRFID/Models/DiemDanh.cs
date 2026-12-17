using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    [Index(nameof(MaBuoiHoc), nameof(MSSV), IsUnique = true, Name = "UX_DiemDanhs_Buoi_SinhVien")]
    public class DiemDanh
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int MaDiemDanh { get; set; }

        [Display(Name = "Buổi học")]
        public int MaBuoiHoc { get; set; }

        [Required, StringLength(20)]
        [Display(Name = "MSSV")]
        public string MSSV { get; set; } = null!;

        [Display(Name = "Thời gian chạm")]
        public DateTime? ThoiGianCham { get; set; }

        [Display(Name = "Trạng thái")]
        public TrangThaiDiemDanh TrangThai { get; set; } = TrangThaiDiemDanh.Vang;

        [StringLength(50)]
        [Display(Name = "Thiết bị")]
        public string? MaTB { get; set; }

        [ForeignKey(nameof(MaBuoiHoc))]
        [ValidateNever]
        public BuoiHoc BuoiHoc { get; set; } = null!;

        [ForeignKey(nameof(MSSV))]
        [ValidateNever]
        public SinhVien SinhVien { get; set; } = null!;

        [ForeignKey(nameof(MaTB))]
        public ThietBi? ThietBi { get; set; }
    }
}
