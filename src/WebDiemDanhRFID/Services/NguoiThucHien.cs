using System.Security.Claims;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Services
{
    // Người đang thao tác (đọc từ cookie đăng nhập). Service dùng để kiểm tra quyền.
    public class NguoiThucHien
    {
        public string MaND { get; set; }
        public VaiTro VaiTro { get; set; }

        public NguoiThucHien(string maND, VaiTro vaiTro)
        {
            MaND = maND;
            VaiTro = vaiTro;
        }

        public bool LaQuanLy
        {
            get { return VaiTro == VaiTro.QuanLy; }
        }
    }

    public static class NguoiThucHienExtensions
    {
        // Cách dùng trong controller: var nguoi = User.LayNguoiThucHien();
        // Đọc MaND và vai trò từ các claim đã lưu trong cookie lúc đăng nhập.
        public static NguoiThucHien LayNguoiThucHien(this ClaimsPrincipal user)
        {
            string? maND = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (maND == null)
            {
                throw new InvalidOperationException("Chưa đăng nhập.");
            }

            string? tenVaiTro = user.FindFirstValue(ClaimTypes.Role);
            VaiTro vaiTro = VaiTro.SinhVien;
            if (tenVaiTro == "GiangVien") vaiTro = VaiTro.GiangVien;
            if (tenVaiTro == "QuanLy") vaiTro = VaiTro.QuanLy;

            return new NguoiThucHien(maND, vaiTro);
        }
    }

    // Kết quả trả về của các thao tác (mở/đóng điểm danh, tạo/sửa tài khoản...)
    public class KetQuaThaoTac
    {
        public bool ThanhCong { get; set; }
        public string ThongBao { get; set; } = "";
        public int? MaBuoiHoc { get; set; }

        // Thao tác thất bại
        public static KetQuaThaoTac Loi(string thongBao)
        {
            return new KetQuaThaoTac { ThanhCong = false, ThongBao = thongBao };
        }

        // Thao tác thành công
        public static KetQuaThaoTac Xong(string thongBao)
        {
            return new KetQuaThaoTac { ThanhCong = true, ThongBao = thongBao };
        }

        // Thao tác thành công, kèm mã buổi học để controller chuyển trang
        public static KetQuaThaoTac Ok(string thongBao, int maBuoiHoc)
        {
            return new KetQuaThaoTac { ThanhCong = true, ThongBao = thongBao, MaBuoiHoc = maBuoiHoc };
        }
    }
}
