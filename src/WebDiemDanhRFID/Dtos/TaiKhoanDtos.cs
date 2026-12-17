using System.ComponentModel.DataAnnotations;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Dtos
{
    public static class QuyTacMatKhau
    {
        public const int DoDaiToiThieu = 8;
    }

    public class DangNhapDto
    {
        [Required(ErrorMessage = "Nhập mã số đăng nhập.")]
        [StringLength(50)]
        [Display(Name = "Mã số đăng nhập")]
        public string TenDangNhap { get; set; } = "";

        [Required(ErrorMessage = "Nhập mật khẩu.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; } = "";

        [Display(Name = "Ghi nhớ đăng nhập")]
        public bool GhiNho { get; set; }

        public string? ReturnUrl { get; set; }
    }

    public class DoiMatKhauDto
    {
        [Required(ErrorMessage = "Nhập mật khẩu hiện tại.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu hiện tại")]
        public string MatKhauCu { get; set; } = "";

        [Required(ErrorMessage = "Nhập mật khẩu mới.")]
        [StringLength(100, MinimumLength = QuyTacMatKhau.DoDaiToiThieu, ErrorMessage = "Mật khẩu mới phải có ít nhất {2} ký tự.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mật khẩu mới")]
        public string MatKhauMoi { get; set; } = "";

        [Compare(nameof(MatKhauMoi), ErrorMessage = "Xác nhận mật khẩu không khớp.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nhập lại mật khẩu mới")]
        public string XacNhan { get; set; } = "";
    }

    public class TaiKhoanFormDto
    {
        public string? MaND { get; set; }   // null khi tạo mới (tự sinh)

        // GV / QL: mã số (MSGV hoặc mã quản lý). SV: bỏ qua, tự lấy MSSV.
        [StringLength(20)]
        [Display(Name = "Mã số đăng nhập")]
        public string? TenDangNhap { get; set; }

        [Display(Name = "Vai trò")]
        public VaiTro VaiTro { get; set; } = VaiTro.GiangVien;

        [StringLength(100)]
        [Display(Name = "Họ tên")]
        public string? HoTen { get; set; }      // GV / QL

        [StringLength(20)]
        [Display(Name = "Sinh viên")]
        public string? MSSV { get; set; }       // SV
        // Mật khẩu ban đầu = tên đăng nhập (bắt đổi ở lần đăng nhập đầu) → không nhập ở form
    }

    public class TaiKhoanDongDto
    {
        public string MaND { get; set; } = "";
        public string TenDangNhap { get; set; } = "";
        public string Ten { get; set; } = "";
        public VaiTro VaiTro { get; set; }
        public string? MSSV { get; set; }
        public bool CoMatKhau { get; set; }
        public int SoLopPhuTrach { get; set; }
    }
}
