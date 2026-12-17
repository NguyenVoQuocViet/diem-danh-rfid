using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    // Kết quả của stored procedure sp_ChuyenCan_SinhVien 
    public class ChuyenCanLopHocPhan : SoLieuChuyenCan
    {
        public string MaLHP { get; set; } = "";
        public string TenHP { get; set; } = "";
        public string? Nhom { get; set; }
        public string? GiangVien { get; set; }
        public int NguongVangToiDa { get; set; }

        // Số buổi vắng ≥ ngưỡng → cảnh báo
        [NotMapped]
        public bool VuotNguong
        {
            get { return SoVang >= NguongVangToiDa; }
        }

        // Chỉ còn vắng thêm 1 buổi nữa là chạm ngưỡng
        [NotMapped]
        public bool SapVuotNguong
        {
            get { return !VuotNguong && SoVang == NguongVangToiDa - 1; }
        }

        // Số buổi còn được phép vắng (không âm)
        [NotMapped]
        public int SoBuoiConDuocVang
        {
            get
            {
                int con = NguongVangToiDa - SoVang;
                if (con < 0)
                {
                    return 0;
                }
                return con;
            }
        }
    }
}
