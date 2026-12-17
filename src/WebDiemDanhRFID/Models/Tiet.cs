using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    public class Tiet
    {
        [Key]
        [Column("Tiet")]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        [Display(Name = "Tiết")]
        public int SoTiet { get; set; }

        [Display(Name = "Giờ bắt đầu")]
        public TimeOnly GioBatDau { get; set; }

        [Display(Name = "Giờ kết thúc")]
        public TimeOnly GioKetThuc { get; set; }

        [InverseProperty(nameof(LichHoc.TietBatDauNav))]
        public ICollection<LichHoc> LichHocBatDaus { get; set; } = new List<LichHoc>();

        [InverseProperty(nameof(LichHoc.TietKetThucNav))]
        public ICollection<LichHoc> LichHocKetThucs { get; set; } = new List<LichHoc>();
    }
}
