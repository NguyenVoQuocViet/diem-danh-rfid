using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    public abstract class SoLieuChuyenCan
    {
        public int SoCoMat { get; set; }
        public int SoDiMuon { get; set; }
        public int SoVang { get; set; }

        // Các thuộc tính tính toán bên dưới không có trong kết quả SP → [NotMapped]

        [NotMapped]
        public int TongBuoi
        {
            get { return SoCoMat + SoDiMuon + SoVang; }
        }

        // Phần trăm chuyên cần = (có mặt + đi muộn) / tổng. Chưa có dữ liệu → 100%.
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
