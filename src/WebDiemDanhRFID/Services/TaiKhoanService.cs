using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Services
{
    // Đăng nhập và quản lý tài khoản.
    // Mật khẩu được băm bằng PasswordHasher của ASP.NET Core (PBKDF2 + salt ngẫu nhiên).
    // Database chỉ lưu chuỗi băm, KHÔNG bao giờ lưu mật khẩu thật.
    public class TaiKhoanService : ITaiKhoanService
    {
        // Tên các claim tự đặt (lưu trong cookie)
        public const string ClaimMSSV = "MSSV";
        public const string ClaimPhienBan = "PhienBan";
        public const string ClaimPhaiDoiMatKhau = "PhaiDoiMatKhau";

        // Sai 5 lần → khóa tài khoản 5 phút
        public const int SoLanSaiToiDa = 5;
        public const int SoPhutKhoa = 5;

        public const string MoTaMatKhauMacDinh =
            "Sinh viên: họ tên + lớp; giảng viên / quản lý: họ tên - viết thường, không dấu, không khoảng trắng";

        private readonly AppDbContext _db;
        private readonly IPasswordHasher<NguoiDung> _hasher;
        private readonly IMemoryCache _cache;
        private readonly ILogger<TaiKhoanService> _logger;

        public TaiKhoanService(AppDbContext db, IPasswordHasher<NguoiDung> hasher, IMemoryCache cache, ILogger<TaiKhoanService> logger)
        {
            _db = db;
            _hasher = hasher;
            _cache = cache;
            _logger = logger;
        }

        // Mật khẩu mặc định
       
        private static readonly string[] BangChuCoDau =
        {
            "aàáạảãâầấậẩẫăằắặẳẵ",
            "eèéẹẻẽêềếệểễ",
            "iìíịỉĩ",
            "oòóọỏõôồốộổỗơờớợởỡ",
            "uùúụủũưừứựửữ",
            "yỳýỵỷỹ",
            "dđ"
        };

        private static char BoDau(char c)
        {
            foreach (string nhom in BangChuCoDau)
            {
                if (nhom.Contains(c))
                {
                    return nhom[0];
                }
            }
            return c;
        }

        public static string ChuanHoaMatKhau(string chuoi)
        {
            // Normalize: gộp chữ và dấu thành một ký tự (một số bộ gõ tách "e" + "dấu sắc" thành 2 ký tự)
            chuoi = chuoi.Normalize(NormalizationForm.FormC).ToLower();

            var ketQua = new StringBuilder();
            foreach (char c in chuoi)
            {
                if (char.IsWhiteSpace(c))
                {
                    continue;   // bỏ khoảng trắng
                }
                ketQua.Append(BoDau(c));
            }
            return ketQua.ToString();
        }

        // Mật khẩu mặc định của một tài khoản (sinh viên thì cần nạp kèm nd.SinhVien)
        public static string MatKhauMacDinh(NguoiDung nd)
        {
            if (nd.VaiTro == VaiTro.SinhVien && nd.SinhVien != null)
            {
                return ChuanHoaMatKhau(nd.SinhVien.HoTen + nd.SinhVien.MaLop);
            }

            if (nd.HoTen != null)
            {
                return ChuanHoaMatKhau(nd.HoTen);
            }
            return ChuanHoaMatKhau(nd.TenDangNhap);
        }

        public static bool LaMatKhauMacDinh(NguoiDung nd, string matKhau)
        {
            return matKhau == MatKhauMacDinh(nd);
        }

        // Tài khoản đã có mật khẩu thật chưa?
        // Chuỗi do PasswordHasher tạo luôn bắt đầu bằng "AQAAAA"; dữ liệu mẫu "PLACEHOLDER_HASH" thì không.
        public static bool CoMatKhau(string? hash)
        {
            return hash != null && hash.StartsWith("AQAAAA");
        }

        // Khóa tạm khi nhập sai nhiều lần
        // Đếm theo TÀI KHOẢN (không theo IP, vì cả lớp dùng chung một WiFi).
        // Lưu trong bộ nhớ (IMemoryCache), tự xóa sau một thời gian.

        private class ThongTinSai
        {
            public int SoLanSai;
            public DateTime? KhoaDen;   // giờ UTC hết khóa; null = không bị khóa
        }

        private static string KhoaCache(string tenDangNhap)
        {
            return "dang-nhap-sai:" + tenDangNhap.Trim().ToLower();
        }

        public int? PhutConKhoa(string tenDangNhap)
        {
            var thongTin = _cache.Get<ThongTinSai>(KhoaCache(tenDangNhap));
            if (thongTin == null || thongTin.KhoaDen == null)
            {
                return null;
            }

            TimeSpan conLai = thongTin.KhoaDen.Value - DateTime.UtcNow;
            if (conLai.TotalSeconds <= 0)
            {
                return null;   // đã hết thời gian khóa
            }
            return (int)Math.Ceiling(conLai.TotalMinutes);
        }

        private void GhiNhanSai(string tenDangNhap)
        {
            string khoa = KhoaCache(tenDangNhap);
            var thongTin = _cache.Get<ThongTinSai>(khoa);
            if (thongTin == null)
            {
                thongTin = new ThongTinSai();
            }

            thongTin.SoLanSai++;
            if (thongTin.SoLanSai >= SoLanSaiToiDa)
            {
                thongTin.KhoaDen = DateTime.UtcNow.AddMinutes(SoPhutKhoa);
                thongTin.SoLanSai = 0;
                _logger.LogWarning("Tạm khóa tài khoản {TenDangNhap} {Phut} phút do sai mật khẩu {N} lần.",
                    tenDangNhap, SoPhutKhoa, SoLanSaiToiDa);
            }

            // Lưu lại vào cache, tự xóa sau 10 phút
            _cache.Set(khoa, thongTin, TimeSpan.FromMinutes(SoPhutKhoa * 2));
        }

        private void XoaDemSai(string tenDangNhap)
        {
            _cache.Remove(KhoaCache(tenDangNhap));
        }

        // Đăng nhập

        public async Task<NguoiDung?> XacThucAsync(string tenDangNhap, string matKhau)
        {
            tenDangNhap = tenDangNhap.Trim();

            var nd = await _db.NguoiDungs
                .Include(n => n.SinhVien)
                .FirstOrDefaultAsync(n => n.TenDangNhap == tenDangNhap);

            // Không có tài khoản (hoặc chưa có mật khẩu)
            if (nd == null || !CoMatKhau(nd.MatKhauHash))
            {
                // Vẫn băm một lần cho tốn thời gian như khi sai mật khẩu,
                // để kẻ dò không đoán được mã đăng nhập nào có tồn tại.
                _hasher.HashPassword(new NguoiDung(), matKhau);
                GhiNhanSai(tenDangNhap);
                return null;
            }

            // So mật khẩu: PasswordHasher lấy salt trong chuỗi băm, băm lại mật khẩu vừa nhập rồi so sánh
            var ketQua = _hasher.VerifyHashedPassword(nd, nd.MatKhauHash, matKhau);

            if (ketQua == PasswordVerificationResult.Failed)
            {
                GhiNhanSai(tenDangNhap);
                return null;
            }

            // Đúng mật khẩu → xóa bộ đếm sai
            XoaDemSai(tenDangNhap);

            // Chuỗi băm theo chuẩn cũ → băm lại theo chuẩn mới
            if (ketQua == PasswordVerificationResult.SuccessRehashNeeded)
            {
                nd.MatKhauHash = _hasher.HashPassword(nd, matKhau);
                await _db.SaveChangesAsync();
            }

            return nd;
        }

        // "Phiên bản" của tài khoản, lưu trong cookie.
        // Khi mật khẩu / vai trò / MSSV thay đổi thì chuỗi này đổi → cookie cũ hết hiệu lực.
        private static string TinhPhienBan(string matKhauHash, VaiTro vaiTro, string? mssv)
        {
            string chuoi = matKhauHash + "|" + (int)vaiTro + "|" + mssv;
            byte[] bam = SHA256.HashData(Encoding.UTF8.GetBytes(chuoi));
            return Convert.ToHexString(bam).Substring(0, 16);
        }

        // Tạo "thẻ căn cước" của người dùng để ghi vào cookie.
        public ClaimsPrincipal TaoPrincipal(NguoiDung nd, bool phaiDoiMatKhau)
        {
            // Tên hiển thị: GV/QL dùng HoTen, sinh viên dùng tên trong bảng SinhViens
            string tenHienThi = nd.TenDangNhap;
            if (nd.HoTen != null)
            {
                tenHienThi = nd.HoTen;
            }
            else if (nd.SinhVien != null)
            {
                tenHienThi = nd.SinhVien.HoTen;
            }

            var claims = new List<Claim>();
            claims.Add(new Claim(ClaimTypes.NameIdentifier, nd.MaND));
            claims.Add(new Claim(ClaimTypes.Name, tenHienThi));
            claims.Add(new Claim(ClaimTypes.Role, nd.VaiTro.ToString()));   // "SinhVien" / "GiangVien" / "QuanLy"
            claims.Add(new Claim(ClaimPhienBan, TinhPhienBan(nd.MatKhauHash, nd.VaiTro, nd.MSSV)));

            if (nd.MSSV != null)
            {
                claims.Add(new Claim(ClaimMSSV, nd.MSSV));
            }
            if (phaiDoiMatKhau)
            {
                claims.Add(new Claim(ClaimPhaiDoiMatKhau, "1"));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            return new ClaimsPrincipal(identity);
        }

        // Gọi ở MỖI request (Program.cs → OnValidatePrincipal)
        public async Task<bool> PhienConHieuLucAsync(ClaimsPrincipal user)
        {
            string? maND = user.FindFirstValue(ClaimTypes.NameIdentifier);
            string? phienBanTrongCookie = user.FindFirstValue(ClaimPhienBan);
            if (maND == null || phienBanTrongCookie == null)
            {
                return false;
            }

            var nd = await _db.NguoiDungs.AsNoTracking().FirstOrDefaultAsync(n => n.MaND == maND);
            if (nd == null)
            {
                return false;   // tài khoản đã bị xóa
            }

            string phienBanHienTai = TinhPhienBan(nd.MatKhauHash, nd.VaiTro, nd.MSSV);
            return phienBanHienTai == phienBanTrongCookie;
        }

        public async Task<NguoiDung?> LayTheoMaAsync(string maND)
        {
            return await _db.NguoiDungs
                .Include(n => n.SinhVien)
                .FirstOrDefaultAsync(n => n.MaND == maND);
        }

        public async Task<KetQuaThaoTac> DoiMatKhauAsync(string maND, string matKhauCu, string matKhauMoi)
        {
            var nd = await LayTheoMaAsync(maND);
            if (nd == null)
            {
                return KetQuaThaoTac.Loi("Không tìm thấy tài khoản.");
            }

            // Kiểm tra mật khẩu cũ
            if (!CoMatKhau(nd.MatKhauHash)
                || _hasher.VerifyHashedPassword(nd, nd.MatKhauHash, matKhauCu) == PasswordVerificationResult.Failed)
            {
                return KetQuaThaoTac.Loi("Mật khẩu hiện tại không đúng.");
            }

            if (matKhauMoi == matKhauCu)
            {
                return KetQuaThaoTac.Loi("Mật khẩu mới phải khác mật khẩu hiện tại.");
            }

            // Không cho đặt mật khẩu dễ đoán: trùng mã đăng nhập, hoặc trùng mật khẩu mặc định (kể cả gõ có dấu)
            bool trungTenDangNhap = matKhauMoi.ToLower() == nd.TenDangNhap.ToLower();
            bool trungMacDinh = ChuanHoaMatKhau(matKhauMoi) == MatKhauMacDinh(nd);
            if (trungTenDangNhap || trungMacDinh)
            {
                return KetQuaThaoTac.Loi("Mật khẩu mới không được trùng mã đăng nhập hoặc mật khẩu mặc định.");
            }

            nd.MatKhauHash = _hasher.HashPassword(nd, matKhauMoi);
            await _db.SaveChangesAsync();
            return KetQuaThaoTac.Xong("Đã đổi mật khẩu. Các phiên đăng nhập khác của tài khoản này sẽ bị đăng xuất.");
        }

        // Quản lý tài khoản

        public async Task<List<TaiKhoanDongDto>> LayDanhSachAsync(VaiTro? vaiTro)
        {
            var query = _db.NguoiDungs.AsNoTracking();
            if (vaiTro != null)
            {
                query = query.Where(n => n.VaiTro == vaiTro);
            }

            var danhSach = await query
                .Include(n => n.SinhVien)
                .Include(n => n.LopHocPhans)
                .OrderByDescending(n => n.VaiTro)
                .ThenBy(n => n.TenDangNhap)
                .ToListAsync();

            var ketQua = new List<TaiKhoanDongDto>();
            foreach (var n in danhSach)
            {
                string ten = "—";
                if (n.HoTen != null) ten = n.HoTen;
                else if (n.SinhVien != null) ten = n.SinhVien.HoTen;

                ketQua.Add(new TaiKhoanDongDto
                {
                    MaND = n.MaND,
                    TenDangNhap = n.TenDangNhap,
                    Ten = ten,
                    VaiTro = n.VaiTro,
                    MSSV = n.MSSV,
                    CoMatKhau = CoMatKhau(n.MatKhauHash),
                    SoLopPhuTrach = n.LopHocPhans.Count
                });
            }
            return ketQua;
        }

        public async Task<KetQuaThaoTac> TaoAsync(TaiKhoanFormDto dto)
        {
            string? loi = await KiemTraAsync(dto, null);
            if (loi != null)
            {
                return KetQuaThaoTac.Loi(loi);
            }

            var nd = new NguoiDung();
            nd.MaND = await SinhMaNguoiDungAsync(dto);
            nd.TenDangNhap = LayTenDangNhap(dto);
            nd.VaiTro = dto.VaiTro;

            if (dto.VaiTro == VaiTro.SinhVien)
            {
                nd.MSSV = dto.MSSV;
                nd.HoTen = null;
                nd.SinhVien = await _db.SinhViens.FindAsync(dto.MSSV);   // cần để tính mật khẩu mặc định
            }
            else
            {
                nd.MSSV = null;
                nd.HoTen = dto.HoTen!.Trim();
            }

            string matKhau = MatKhauMacDinh(nd);
            nd.MatKhauHash = _hasher.HashPassword(nd, matKhau);

            _db.NguoiDungs.Add(nd);
            await _db.SaveChangesAsync();
            return KetQuaThaoTac.Xong($"Đã tạo tài khoản {nd.TenDangNhap} ({nd.MaND}). Mật khẩu mặc định: {matKhau} — phải đổi ở lần đăng nhập đầu.");
        }

        public async Task<KetQuaThaoTac> CapNhatAsync(string maNguoiSua, TaiKhoanFormDto dto)
        {
            var nd = await _db.NguoiDungs.FirstOrDefaultAsync(n => n.MaND == dto.MaND);
            if (nd == null)
            {
                return KetQuaThaoTac.Loi("Không tìm thấy tài khoản.");
            }

            if (nd.MaND == maNguoiSua && dto.VaiTro != nd.VaiTro)
            {
                return KetQuaThaoTac.Loi("Không thể tự đổi vai trò của chính mình.");
            }

            if (nd.VaiTro == VaiTro.GiangVien && dto.VaiTro != VaiTro.GiangVien)
            {
                bool dangDayLop = await _db.LopHocPhans.AnyAsync(l => l.MaGV == nd.MaND);
                if (dangDayLop)
                {
                    return KetQuaThaoTac.Loi("Giảng viên đang phụ trách lớp học phần; hãy phân công lại các lớp trước khi đổi vai trò.");
                }
            }

            string? loi = await KiemTraAsync(dto, nd.MaND);
            if (loi != null)
            {
                return KetQuaThaoTac.Loi(loi);
            }

            nd.TenDangNhap = LayTenDangNhap(dto);
            nd.VaiTro = dto.VaiTro;
            if (dto.VaiTro == VaiTro.SinhVien)
            {
                nd.MSSV = dto.MSSV;
                nd.HoTen = null;
            }
            else
            {
                nd.MSSV = null;
                nd.HoTen = dto.HoTen!.Trim();
            }

            await _db.SaveChangesAsync();
            return KetQuaThaoTac.Xong($"Đã cập nhật tài khoản {nd.TenDangNhap}.");
        }

        public async Task<KetQuaThaoTac> DatLaiMatKhauAsync(string maND)
        {
            var nd = await LayTheoMaAsync(maND);
            if (nd == null)
            {
                return KetQuaThaoTac.Loi("Không tìm thấy tài khoản.");
            }

            string matKhau = MatKhauMacDinh(nd);
            nd.MatKhauHash = _hasher.HashPassword(nd, matKhau);
            await _db.SaveChangesAsync();

            XoaDemSai(nd.TenDangNhap);   // mở khóa nếu đang bị khóa tạm
            return KetQuaThaoTac.Xong($"Đã đặt lại mật khẩu của {nd.TenDangNhap} về mặc định ({matKhau}). Tài khoản bị đăng xuất khỏi mọi thiết bị và phải đổi mật khẩu khi đăng nhập lại.");
        }

        public async Task<KetQuaThaoTac> XoaAsync(string maNguoiXoa, string maND)
        {
            if (maND == maNguoiXoa)
            {
                return KetQuaThaoTac.Loi("Không thể tự xóa tài khoản của mình.");
            }

            var nd = await _db.NguoiDungs.FirstOrDefaultAsync(n => n.MaND == maND);
            if (nd == null)
            {
                return KetQuaThaoTac.Loi("Không tìm thấy tài khoản.");
            }

            int soLop = await _db.LopHocPhans.CountAsync(l => l.MaGV == maND);
            if (soLop > 0)
            {
                return KetQuaThaoTac.Loi($"Không thể xóa: giảng viên đang phụ trách {soLop} lớp học phần.");
            }

            if (nd.VaiTro == VaiTro.QuanLy)
            {
                int soQuanLy = await _db.NguoiDungs.CountAsync(n => n.VaiTro == VaiTro.QuanLy);
                if (soQuanLy <= 1)
                {
                    return KetQuaThaoTac.Loi("Không thể xóa tài khoản quản lý cuối cùng.");
                }
            }

            _db.NguoiDungs.Remove(nd);
            await _db.SaveChangesAsync();
            return KetQuaThaoTac.Xong($"Đã xóa tài khoản {nd.TenDangNhap}.");
        }

        public async Task<KetQuaThaoTac> TaoChoSinhVienAsync()
        {
            // Các mã đăng nhập đã được dùng
            List<string> tenDaDung = await _db.NguoiDungs.Select(n => n.TenDangNhap).ToListAsync();

            // Sinh viên chưa có tài khoản
            List<SinhVien> chuaCoTaiKhoan = await _db.SinhViens.Where(s => !s.TaiKhoans.Any()).ToListAsync();

            int soDaTao = 0;
            var boQua = new List<string>();

            foreach (var sv in chuaCoTaiKhoan)
            {
                // MSSV trùng mã đăng nhập của GV/QL nào đó → bỏ qua
                if (tenDaDung.Contains(sv.MSSV))
                {
                    boQua.Add(sv.MSSV);
                    continue;
                }

                var nd = new NguoiDung();
                nd.MaND = MaNguoiDungSinhVien(sv.MSSV);
                nd.TenDangNhap = sv.MSSV;
                nd.VaiTro = VaiTro.SinhVien;
                nd.MSSV = sv.MSSV;
                nd.SinhVien = sv;
                nd.MatKhauHash = _hasher.HashPassword(nd, MatKhauMacDinh(nd));

                _db.NguoiDungs.Add(nd);
                soDaTao++;
            }
            await _db.SaveChangesAsync();

            string thongBao = $"Đã tạo {soDaTao} tài khoản sinh viên (đăng nhập bằng MSSV, mật khẩu mặc định = họ tên + lớp viết thường không dấu; phải đổi ở lần đăng nhập đầu).";
            if (boQua.Count > 0)
            {
                thongBao += $" Bỏ qua {boQua.Count} SV vì mã đăng nhập đã bị dùng: {string.Join(", ", boQua)}.";
            }
            return KetQuaThaoTac.Xong(thongBao);
        }

        public async Task<int> KhoiTaoMatKhauAsync()
        {
            var tatCa = await _db.NguoiDungs.Include(n => n.SinhVien).ToListAsync();

            int soDaDat = 0;
            foreach (var nd in tatCa)
            {
                if (CoMatKhau(nd.MatKhauHash))
                {
                    continue;   // đã có mật khẩu thật
                }

                nd.MatKhauHash = _hasher.HashPassword(nd, MatKhauMacDinh(nd));
                soDaDat++;
                _logger.LogWarning("Đã đặt mật khẩu mặc định cho {TenDangNhap} ({MaND}); phải đổi ở lần đăng nhập đầu.", nd.TenDangNhap, nd.MaND);
            }

            if (soDaDat > 0)
            {
                await _db.SaveChangesAsync();
            }
            return soDaDat;
        }

        // Hàm hỗ trợ

        // Kiểm tra dữ liệu form tạo/sửa tài khoản. Trả về câu báo lỗi, hoặc null nếu hợp lệ.
        // maNDDangSua = null khi tạo mới.
        private async Task<string?> KiemTraAsync(TaiKhoanFormDto dto, string? maNDDangSua)
        {
            if (dto.VaiTro == VaiTro.SinhVien)
            {
                if (string.IsNullOrEmpty(dto.MSSV))
                {
                    return "Chọn sinh viên cho tài khoản vai trò Sinh viên.";
                }

                bool coSinhVien = await _db.SinhViens.AnyAsync(s => s.MSSV == dto.MSSV);
                if (!coSinhVien)
                {
                    return "Không tìm thấy sinh viên.";
                }

                bool daCoTaiKhoan = await _db.NguoiDungs.AnyAsync(n => n.MSSV == dto.MSSV && n.MaND != maNDDangSua);
                if (daCoTaiKhoan)
                {
                    return "Sinh viên này đã có tài khoản.";
                }
            }
            else
            {
                // Giảng viên / Quản lý: mã đăng nhập chỉ gồm chữ số, ví dụ 10011001
                if (!LaMaSoHopLe(dto.TenDangNhap))
                {
                    return "Mã số đăng nhập chỉ gồm chữ số (4–20 số), ví dụ 10011001.";
                }

                if (string.IsNullOrWhiteSpace(dto.HoTen))
                {
                    return "Nhập họ tên cho giảng viên / quản lý.";
                }
            }

            // Mã đăng nhập không được trùng với tài khoản khác (kể cả MSSV của sinh viên)
            string ten = LayTenDangNhap(dto);
            bool daDung = await _db.NguoiDungs.AnyAsync(n => n.TenDangNhap == ten && n.MaND != maNDDangSua);
            if (daDung)
            {
                return $"Mã đăng nhập {ten} đã được dùng.";
            }

            return null;
        }

        // Chuỗi chỉ gồm chữ số, dài 4–20 ký tự
        private static bool LaMaSoHopLe(string? ma)
        {
            if (ma == null)
            {
                return false;
            }

            ma = ma.Trim();
            if (ma.Length < 4 || ma.Length > 20)
            {
                return false;
            }

            foreach (char c in ma)
            {
                if (c < '0' || c > '9')
                {
                    return false;
                }
            }
            return true;
        }

        // Sinh viên đăng nhập bằng MSSV; GV/QL đăng nhập bằng mã số nhập trong form
        private static string LayTenDangNhap(TaiKhoanFormDto dto)
        {
            if (dto.VaiTro == VaiTro.SinhVien)
            {
                return dto.MSSV ?? "";
            }
            return (dto.TenDangNhap ?? "").Trim();
        }

        // MaND của sinh viên = "SV" + MSSV (cột MaND tối đa 20 ký tự)
        private static string MaNguoiDungSinhVien(string mssv)
        {
            string ma = "SV" + mssv;
            if (ma.Length > 20)
            {
                ma = ma.Substring(0, 20);
            }
            return ma;
        }

        // Sinh MaND mới: GV001, GV002... cho giảng viên; AD001, AD002... cho quản lý
        private async Task<string> SinhMaNguoiDungAsync(TaiKhoanFormDto dto)
        {
            if (dto.VaiTro == VaiTro.SinhVien)
            {
                return MaNguoiDungSinhVien(dto.MSSV!);
            }

            string tienTo = "AD";
            if (dto.VaiTro == VaiTro.GiangVien)
            {
                tienTo = "GV";
            }

            // Tìm số lớn nhất đang dùng, rồi cộng 1
            List<string> dsMa = await _db.NguoiDungs
                .Where(n => n.MaND.StartsWith(tienTo))
                .Select(n => n.MaND)
                .ToListAsync();

            int soLonNhat = 0;
            foreach (string ma in dsMa)
            {
                string phanSo = ma.Substring(tienTo.Length);   // "GV007" → "007"
                if (int.TryParse(phanSo, out int so) && so > soLonNhat)
                {
                    soLonNhat = so;
                }
            }

            int soMoi = soLonNhat + 1;
            return tienTo + soMoi.ToString("D3");   // D3 = đủ 3 chữ số: 8 → "008"
        }
    }
}
