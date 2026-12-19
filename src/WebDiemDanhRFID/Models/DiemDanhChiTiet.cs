namespace WebDiemDanhRFID.Models
{
    // Kết quả stored procedure sp_DiemDanh_LopHocPhan
    public class DiemDanhChiTiet
    {
        public int MaBuoiHoc { get; set; }
        public string MSSV { get; set; } = "";
        public TrangThaiDiemDanh TrangThai { get; set; }
        public DateTime? ThoiGianCham { get; set; }
    }
}
