using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    public class BuoiHoc
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Display(Name = "Mã buổi học")]
        public int MaBuoiHoc { get; set; }

        [Display(Name = "Lịch học")]
        public int MaLich { get; set; }

        [Display(Name = "Ngày")]
        public DateOnly Ngay { get; set; }

        [Display(Name = "Giờ mở")]
        public DateTime? NgayMo { get; set; }

        [Display(Name = "Giờ đóng")]
        public DateTime? NgayDong { get; set; }

        [Range(0, 300)]
        [Display(Name = "Mốc đi muộn (phút)")]
        public int MocDiMuonPhut { get; set; } = 10;

        [Display(Name = "Trạng thái")]
        public TrangThaiBuoiHoc TrangThai { get; set; } = TrangThaiBuoiHoc.ChuaMo;

        [ForeignKey(nameof(MaLich))]
        [ValidateNever]
        public LichHoc LichHoc { get; set; } = null!;

        public ICollection<DiemDanh> DiemDanhs { get; set; } = new List<DiemDanh>();
    }
}
