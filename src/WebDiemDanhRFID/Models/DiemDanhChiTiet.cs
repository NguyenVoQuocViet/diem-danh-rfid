namespace WebDiemDanhRFID.Models
{
    // Kết quả của stored procedure sp_DiemDanh_LopHocPhan (keyless entity — không phải bảng).
    // Mỗi đối tượng = một bản ghi điểm danh (sinh viên, buổi). Dùng khi xuất Excel.
    public class DiemDanhChiTiet
    {
        public int MaBuoiHoc { get; set; }
        public string MSSV { get; set; } = "";
        public TrangThaiDiemDanh TrangThai { get; set; }
        public DateTime? ThoiGianCham { get; set; }
    }
}
