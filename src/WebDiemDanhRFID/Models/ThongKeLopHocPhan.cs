namespace WebDiemDanhRFID.Models
{
    // Kết quả của stored procedure sp_ThongKe_LopHocPhan
    public class ThongKeLopHocPhan : SoLieuChuyenCan
    {
        public string MaLHP { get; set; } = "";
        public string TenHP { get; set; } = "";
        public string? Nhom { get; set; }
        public string? GiangVien { get; set; }
        public int NguongVangToiDa { get; set; }
        public int SiSo { get; set; }
        public int SoBuoiDaDong { get; set; }
        public int SoSinhVienVuotNguong { get; set; }
    }
}
