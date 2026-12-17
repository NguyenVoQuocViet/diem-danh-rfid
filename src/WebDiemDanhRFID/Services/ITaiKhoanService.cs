using System.Security.Claims;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Services
{
    public interface ITaiKhoanService
    {
        // Đăng nhập

        // Tài khoản đang bị khóa tạm (sai mật khẩu nhiều lần)? Trả về số phút còn lại, null = không bị khóa.
        int? PhutConKhoa(string tenDangNhap);

        // Kiểm tra mã đăng nhập + mật khẩu. Đúng → trả về tài khoản; sai → null.
        Task<NguoiDung?> XacThucAsync(string tenDangNhap, string matKhau);

        // Tạo thông tin người dùng (claims) để ghi vào cookie đăng nhập.
        ClaimsPrincipal TaoPrincipal(NguoiDung nd, bool phaiDoiMatKhau);

        // Cookie còn hợp lệ không? (tài khoản còn tồn tại, chưa bị đổi mật khẩu / vai trò)
        Task<bool> PhienConHieuLucAsync(ClaimsPrincipal user);

        Task<NguoiDung?> LayTheoMaAsync(string maND);

        Task<KetQuaThaoTac> DoiMatKhauAsync(string maND, string matKhauCu, string matKhauMoi);

        // Quản lý tài khoản (chỉ Quản lý)

        Task<List<TaiKhoanDongDto>> LayDanhSachAsync(VaiTro? vaiTro);
        Task<KetQuaThaoTac> TaoAsync(TaiKhoanFormDto dto);
        Task<KetQuaThaoTac> CapNhatAsync(string maNguoiSua, TaiKhoanFormDto dto);

        // Đặt lại mật khẩu về mặc định (SV: họ tên + lớp; GV/QL: họ tên).
        Task<KetQuaThaoTac> DatLaiMatKhauAsync(string maND);

        Task<KetQuaThaoTac> XoaAsync(string maNguoiXoa, string maND);

        // Tạo tài khoản cho mọi sinh viên chưa có tài khoản (đăng nhập bằng MSSV).
        Task<KetQuaThaoTac> TaoChoSinhVienAsync();

        // Chạy lúc khởi động: tài khoản còn "PLACEHOLDER_HASH" → đặt mật khẩu mặc định.
        Task<int> KhoiTaoMatKhauAsync();
    }
}
