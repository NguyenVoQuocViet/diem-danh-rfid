namespace WebDiemDanhRFID.Models
{
    // Kết quả của stored procedure sp_LichSuDiemDanh_SinhVien 
    public class LichSuDiemDanh
    {
        public int MaBuoiHoc { get; set; }
        public DateOnly Ngay { get; set; }
        public string MaLHP { get; set; } = "";
        public string TenHP { get; set; } = "";
        public int Thu { get; set; }
        public int TietBatDau { get; set; }
        public int TietKetThuc { get; set; }
        public TimeOnly GioBatDau { get; set; }
        public TimeOnly GioKetThuc { get; set; }
        public string? Phong { get; set; }
        public TrangThaiBuoiHoc TrangThaiBuoi { get; set; }

        // null = chưa có bản ghi điểm danh (buổi đang mở mà sinh viên chưa chạm thẻ)
        public TrangThaiDiemDanh? TrangThaiDiemDanh { get; set; }

        public DateTime? ThoiGianCham { get; set; }
    }
}
