using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    public abstract class SoLieuChuyenCan
    {
        public int SoCoMat { get; set; }
        public int SoDiMuon { get; set; }
        public int SoVang { get; set; }

        // Thuộc tính tính toán

        [NotMapped]
        public int TongBuoi
        {
            get { return SoCoMat + SoDiMuon + SoVang; }
        }

        // % chuyên cần
        [NotMapped]
        public int PhanTramChuyenCan
        {
            get
            {
                if (TongBuoi == 0)
                {
                    return 100;
                }
                double tiLe = (SoCoMat + SoDiMuon) * 100.0 / TongBuoi;
                return (int)Math.Round(tiLe);
            }
        }
    }
}
