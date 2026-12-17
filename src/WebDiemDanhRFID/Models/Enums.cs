namespace WebDiemDanhRFID.Models
{
    // Giá trị số khớp đúng với cột int trong database (mục 4 CLAUDE.md).
    public enum VaiTro
    {
        SinhVien = 0,
        GiangVien = 1,
        QuanLy = 2
    }

    public enum TrangThaiBuoiHoc
    {
        ChuaMo = 0,
        DangMo = 1,
        DaDong = 2
    }

    public enum TrangThaiDiemDanh
    {
        CoMat = 0,
        DiMuon = 1,
        Vang = 2
    }

    // Loại log trong bảng Logs
    public enum LoaiLog
    {
        QuetThe = 0,     // ESP32 gửi lên một lần quét thẻ
        DiemDanh = 1     // giảng viên / quản lý mở, đóng, cài giờ điểm danh
    }
}
