namespace WebDiemDanhRFID.Models
{
    // Kết quả của stored procedure sp_ThongKe_BuoiHoc_LopHocPhan
    public class ThongKeBuoiHoc : SoLieuChuyenCan
    {
        public int MaBuoiHoc { get; set; }
        public DateOnly Ngay { get; set; }
        public int Thu { get; set; }
        public int TietBatDau { get; set; }
        public int TietKetThuc { get; set; }
        public string? Phong { get; set; }
        public TrangThaiBuoiHoc TrangThaiBuoi { get; set; }
    }
}
