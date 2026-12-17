using System.ComponentModel.DataAnnotations.Schema;

namespace WebDiemDanhRFID.Models
{
    // Kết quả của stored procedure sp_ThongKe_SinhVien_LopHocPhan
    public class ThongKeSinhVien : SoLieuChuyenCan
    {
        public string MSSV { get; set; } = "";
        public string HoTen { get; set; } = "";
        public string? MaLop { get; set; }
        public int NguongVangToiDa { get; set; }

        [NotMapped]
        public bool VuotNguong
        {
            get { return SoVang >= NguongVangToiDa; }
        }

        [NotMapped]
        public bool SapVuotNguong
        {
            get { return !VuotNguong && SoVang == NguongVangToiDa - 1; }
        }
    }
}
