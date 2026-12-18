using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Hubs;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Services
{
    // Nghiệp vụ điểm danh: nhận chạm thẻ từ ESP32, mở/đóng điểm danh, cài giờ.
    public class DiemDanhService : IDiemDanhService
    {
        public const int MocDiMuonToiDa = 120;   // phút

        // Chống gian lận: chỉ nhận chạm thẻ trong khung giờ của buổi học.
        // Cho chạm sớm tối đa SoPhutChamSom phút trước giờ mở điểm danh; hết tiết cuối thì không nhận nữa.
        public const int SoPhutChamSom = 15;

        private readonly AppDbContext _db;
        private readonly IHubContext<DiemDanhHub> _hub;
        private readonly ITheLaGanDay _theLa;
        private readonly ILogger<DiemDanhService> _logger;

        public DiemDanhService(AppDbContext db, IHubContext<DiemDanhHub> hub, ITheLaGanDay theLa, ILogger<DiemDanhService> logger)
        {
            _db = db;
            _hub = hub;
            _theLa = theLa;
            _logger = logger;
        }

        // Phân quyền (mục 7): GV chỉ thấy lớp có MaGV = mình, QL thấy tất cả

        private IQueryable<BuoiHoc> BuoiCuaNguoi(NguoiThucHien nguoi)
        {
            if (nguoi.LaQuanLy)
            {
                return _db.BuoiHocs;
            }
            return _db.BuoiHocs.Where(b => b.LichHoc.LopHocPhan.MaGV == nguoi.MaND);
        }

        private IQueryable<LichHoc> LichCuaNguoi(NguoiThucHien nguoi)
        {
            if (nguoi.LaQuanLy)
            {
                return _db.LichHocs;
            }
            return _db.LichHocs.Where(l => l.LopHocPhan.MaGV == nguoi.MaND);
        }

        // Chạm thẻ (ESP32 gọi POST /api/attendance)

        public async Task<AttendanceResponse> XuLyChamTheAsync(string uid, string deviceId)
        {
            uid = uid.Trim().ToUpper();
            deviceId = deviceId.Trim();
            DateTime now = GioVietNam.BayGio();

            // Log quét thẻ: hàm KiemTraVaDiemDanhAsync điền dần phòng, MSSV, buổi học
            var log = new Log();
            log.LoaiLog = LoaiLog.QuetThe;
            log.ThoiGian = now;
            log.Uid = uid;
            log.MaTB = deviceId;

            AttendanceResponse ketQua = await KiemTraVaDiemDanhAsync(uid, deviceId, now, log);

            // Ghi log cho MỌI lần quét, kể cả bị từ chối
            log.HanhDong = ketQua.KetQua;
            log.NoiDung = ketQua.ThongBao;
            await GhiLogAsync(log);

            return ketQua;
        }

        // Các bước kiểm tra theo quy tắc mục 6 + chống gian lận, rồi lưu điểm danh
        private async Task<AttendanceResponse> KiemTraVaDiemDanhAsync(string uid, string deviceId, DateTime now, Log log)
        {

            // Thiết bị → phòng. Cập nhật lần kết nối cuối.
            var thietBi = await _db.ThietBis.FirstOrDefaultAsync(t => t.MaTB == deviceId);
            if (thietBi == null)
            {
                return TaoKetQua(KetQuaDiemDanh.TheLa, "", "Thiết bị chưa được đăng ký");
            }

            thietBi.LanKetNoiCuoi = now;
            await _db.SaveChangesAsync();
            log.Phong = thietBi.Phong;

            if (!thietBi.DangHoatDong || string.IsNullOrEmpty(thietBi.Phong))
            {
                return TaoKetQua(KetQuaDiemDanh.TheLa, "", "Thiết bị đang bị tắt hoặc chưa gán phòng");
            }

            // UID thẻ → sinh viên
            var sinhVien = await _db.SinhViens.FirstOrDefaultAsync(s => s.UidThe == uid);
            if (sinhVien == null)
            {
                _theLa.GhiNhan(uid, thietBi.MaTB, thietBi.Phong, now);   // lưu lại để quản lý gán thẻ
                return TaoKetQua(KetQuaDiemDanh.TheLa, "", "Thẻ chưa được đăng ký");
            }
            log.MSSV = sinhVien.MSSV;

            // Tìm buổi đang mở tại phòng của thiết bị
            var buoi = await _db.BuoiHocs
                .Include(b => b.LichHoc).ThenInclude(l => l.TietBatDauNav)
                .Include(b => b.LichHoc).ThenInclude(l => l.TietKetThucNav)
                .Where(b => b.TrangThai == TrangThaiBuoiHoc.DangMo && b.LichHoc.Phong == thietBi.Phong)
                .OrderByDescending(b => b.NgayMo)
                .FirstOrDefaultAsync();
            if (buoi == null)
            {
                return TaoKetQua(KetQuaDiemDanh.NgoaiGio, sinhVien.HoTen, "Phòng chưa mở điểm danh");
            }
            string maLHP = buoi.LichHoc.MaLHP;
            log.MaBuoiHoc = buoi.MaBuoiHoc;

            // Chống gian lận: chặn chạm ngoài khung giờ của buổi học
            // (vd buổi quên đóng từ hôm trước, hoặc chạm sau khi đã hết tiết)
            string? loiKhungGio = KiemTraKhungGio(buoi, now);
            if (loiKhungGio != null)
            {
                return TaoKetQua(KetQuaDiemDanh.NgoaiGio, sinhVien.HoTen, loiKhungGio);
            }

            // Sinh viên phải có tên trong lớp học phần
            bool daDangKy = await _db.DangKyHocPhans.AnyAsync(d => d.MSSV == sinhVien.MSSV && d.MaLHP == maLHP);
            if (!daDangKy)
            {
                return TaoKetQua(KetQuaDiemDanh.ChuaDangKy, sinhVien.HoTen, "Không có tên trong lớp " + maLHP);
            }

            // Chặn điểm danh trùng
            bool daDiemDanh = await _db.DiemDanhs.AnyAsync(d => d.MaBuoiHoc == buoi.MaBuoiHoc && d.MSSV == sinhVien.MSSV);
            if (daDiemDanh)
            {
                return TaoKetQua(KetQuaDiemDanh.DaDiemDanh, sinhVien.HoTen, "Đã điểm danh trước đó");
            }

            // Phân loại. Chạm trước (giờ mở + mốc đi muộn) → có mặt, sau đó → đi muộn
            DateTime gioMo = buoi.NgayMo ?? now;
            DateTime hanCoMat = gioMo.AddMinutes(buoi.MocDiMuonPhut);
            bool coMat = now <= hanCoMat;

            // Lưu điểm danh
            var diemDanh = new DiemDanh();
            diemDanh.MaBuoiHoc = buoi.MaBuoiHoc;
            diemDanh.MSSV = sinhVien.MSSV;
            diemDanh.ThoiGianCham = now;
            diemDanh.MaTB = thietBi.MaTB;
            if (coMat)
            {
                diemDanh.TrangThai = TrangThaiDiemDanh.CoMat;
            }
            else
            {
                diemDanh.TrangThai = TrangThaiDiemDanh.DiMuon;
            }

            _db.DiemDanhs.Add(diemDanh);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                // Hai lần chạm gần như cùng lúc: unique (MaBuoiHoc, MSSV) trong DB chặn bản ghi thứ hai
                if (LaLoiTrungKhoa(ex))
                {
                    // Bỏ bản ghi lỗi khỏi DbContext để lần SaveChanges sau (ghi log) không lưu lại nó
                    _db.Entry(diemDanh).State = EntityState.Detached;
                    return TaoKetQua(KetQuaDiemDanh.DaDiemDanh, sinhVien.HoTen, "Đã điểm danh trước đó");
                }
                throw;
            }

            string ketQua = coMat ? KetQuaDiemDanh.CoMat : KetQuaDiemDanh.DiMuon;

            // Đẩy realtime xuống trang giảng viên
            var suKien = new DiemDanhMoiDto
            {
                MaDiemDanh = diemDanh.MaDiemDanh,
                MaBuoiHoc = buoi.MaBuoiHoc,
                MaLHP = maLHP,
                MSSV = sinhVien.MSSV,
                HoTen = sinhVien.HoTen,
                KetQua = ketQua,
                ThoiGianCham = now,
                MaTB = thietBi.MaTB,
                Phong = thietBi.Phong
            };
            await GuiSignalRAsync(buoi.MaBuoiHoc, DiemDanhHub.TenSuKien, suKien);

            // Trả kết quả cho ESP32
            if (coMat)
            {
                return TaoKetQua(ketQua, sinhVien.HoTen, $"Có mặt lúc {now:HH:mm}");
            }
            int soPhutMuon = (int)Math.Ceiling((now - hanCoMat).TotalMinutes);
            return TaoKetQua(ketQua, sinhVien.HoTen, $"Đi muộn {soPhutMuon} phút");
        }

        // Theo dõi realtime

        public async Task<List<BuoiDangMoDto>> LayBuoiDangMoAsync(NguoiThucHien nguoi)
        {
            return await BuoiCuaNguoi(nguoi)
                .Where(b => b.TrangThai == TrangThaiBuoiHoc.DangMo)
                .OrderBy(b => b.LichHoc.Phong)
                .Select(b => new BuoiDangMoDto
                {
                    MaBuoiHoc = b.MaBuoiHoc,
                    MaLHP = b.LichHoc.MaLHP,
                    TenHP = b.LichHoc.LopHocPhan.HocPhan.TenHP,
                    Nhom = b.LichHoc.LopHocPhan.Nhom,
                    GiangVien = b.LichHoc.LopHocPhan.GiangVien != null ? b.LichHoc.LopHocPhan.GiangVien.HoTen : null,
                    Phong = b.LichHoc.Phong,
                    Ngay = b.Ngay,
                    NgayMo = b.NgayMo,
                    MocDiMuonPhut = b.MocDiMuonPhut,
                    SiSo = b.LichHoc.LopHocPhan.DangKyHocPhans.Count,
                    DaCham = b.DiemDanhs.Count(d => d.ThoiGianCham != null)
                })
                .ToListAsync();
        }

        public async Task<bool> CoQuyenVoiBuoiAsync(NguoiThucHien nguoi, int maBuoiHoc)
        {
            return await BuoiCuaNguoi(nguoi).AnyAsync(b => b.MaBuoiHoc == maBuoiHoc);
        }

        public async Task<ChiTietBuoiDto?> LayChiTietBuoiAsync(NguoiThucHien nguoi, int maBuoiHoc)
        {
            // Thông tin chung của buổi
            var buoi = await BuoiCuaNguoi(nguoi)
                .Where(b => b.MaBuoiHoc == maBuoiHoc)
                .Select(b => new ChiTietBuoiDto
                {
                    MaBuoiHoc = b.MaBuoiHoc,
                    MaLHP = b.LichHoc.MaLHP,
                    TenHP = b.LichHoc.LopHocPhan.HocPhan.TenHP,
                    Nhom = b.LichHoc.LopHocPhan.Nhom,
                    GiangVien = b.LichHoc.LopHocPhan.GiangVien != null ? b.LichHoc.LopHocPhan.GiangVien.HoTen : null,
                    Phong = b.LichHoc.Phong,
                    Ngay = b.Ngay,
                    TietHoc = b.LichHoc.TietBatDauNav.GioBatDau.ToString("HH:mm") + " – "
                            + b.LichHoc.TietKetThucNav.GioKetThuc.ToString("HH:mm")
                            + " (tiết " + b.LichHoc.TietBatDau + "–" + b.LichHoc.TietKetThuc + ")",
                    NgayMo = b.NgayMo,
                    NgayDong = b.NgayDong,
                    MocDiMuonPhut = b.MocDiMuonPhut,
                    TrangThai = b.TrangThai,
                    SiSo = b.LichHoc.LopHocPhan.DangKyHocPhans.Count
                })
                .FirstOrDefaultAsync();
            if (buoi == null)
            {
                return null;
            }

            // Danh sách SV đã chạm thẻ (mới nhất lên đầu)
            buoi.DaCham = await _db.DiemDanhs
                .Where(d => d.MaBuoiHoc == maBuoiHoc && d.ThoiGianCham != null)
                .OrderByDescending(d => d.ThoiGianCham)
                .Select(d => new DiemDanhMoiDto
                {
                    MaDiemDanh = d.MaDiemDanh,
                    MaBuoiHoc = d.MaBuoiHoc,
                    MaLHP = buoi.MaLHP,
                    MSSV = d.MSSV,
                    HoTen = d.SinhVien.HoTen,
                    KetQua = d.TrangThai == TrangThaiDiemDanh.CoMat ? KetQuaDiemDanh.CoMat : KetQuaDiemDanh.DiMuon,
                    ThoiGianCham = d.ThoiGianCham ?? DateTime.MinValue,   // đã lọc != null ở trên
                    MaTB = d.MaTB,
                    Phong = d.ThietBi != null ? d.ThietBi.Phong : null
                })
                .ToListAsync();

            // Danh sách SV đã đăng ký lớp
            var dangKy = await _db.DangKyHocPhans
                .Where(dk => dk.MaLHP == buoi.MaLHP)
                .OrderBy(dk => dk.MSSV)
                .Select(dk => new SinhVienRutGonDto { MSSV = dk.MSSV, HoTen = dk.SinhVien.HoTen })
                .ToListAsync();

            // SV chưa chạm = đã đăng ký nhưng không có trong danh sách đã chạm
            var mssvDaCham = new List<string>();
            foreach (var d in buoi.DaCham)
            {
                mssvDaCham.Add(d.MSSV);
            }

            buoi.ChuaCham = new List<SinhVienRutGonDto>();
            foreach (var sv in dangKy)
            {
                if (!mssvDaCham.Contains(sv.MSSV))
                {
                    buoi.ChuaCham.Add(sv);
                }
            }

            return buoi;
        }

        // Lịch dạy & buổi học

        public async Task<TrangBuoiHocDto> LayLichDayTheoNgayAsync(NguoiThucHien nguoi, DateOnly ngay)
        {
            int thu = GioVietNam.LayThu(ngay);

            // Lịch học đúng thứ của ngày, cộng thêm lịch có buổi học bù vào đúng ngày này
            var lichTrongNgay = await LichCuaNguoi(nguoi)
                .Where(l => l.Thu == thu || l.BuoiHocs.Any(b => b.Ngay == ngay))
                .OrderBy(l => l.TietBatDau)
                .ThenBy(l => l.Phong)
                .Select(l => new LichDayTrongNgayDto
                {
                    MaLich = l.MaLich,
                    MaLHP = l.MaLHP,
                    TenHP = l.LopHocPhan.HocPhan.TenHP,
                    Nhom = l.LopHocPhan.Nhom,
                    GiangVien = l.LopHocPhan.GiangVien != null ? l.LopHocPhan.GiangVien.HoTen : null,
                    Thu = l.Thu,
                    TietBatDau = l.TietBatDau,
                    TietKetThuc = l.TietKetThuc,
                    GioBatDau = l.TietBatDauNav.GioBatDau,
                    GioKetThuc = l.TietKetThucNav.GioKetThuc,
                    Phong = l.Phong,
                    SiSo = l.LopHocPhan.DangKyHocPhans.Count,
                    HocBu = l.Thu != thu
                })
                .ToListAsync();

            // Gắn thông tin buổi học (nếu đã tạo) vào từng lịch
            foreach (var lich in lichTrongNgay)
            {
                var buoi = await _db.BuoiHocs
                    .Include(b => b.DiemDanhs)
                    .FirstOrDefaultAsync(b => b.MaLich == lich.MaLich && b.Ngay == ngay);
                if (buoi == null)
                {
                    continue;
                }

                lich.MaBuoiHoc = buoi.MaBuoiHoc;
                lich.TrangThai = buoi.TrangThai;
                lich.NgayMo = buoi.NgayMo;
                lich.NgayDong = buoi.NgayDong;
                lich.MocDiMuonPhut = buoi.MocDiMuonPhut;
                lich.DaCham = buoi.DiemDanhs.Count(d => d.ThoiGianCham != null);
                lich.Vang = buoi.DiemDanhs.Count(d => d.TrangThai == TrangThaiDiemDanh.Vang);
            }

            // Tất cả lịch của người này (cho ô chọn "tạo buổi học bù")
            var tatCaLich = await LichCuaNguoi(nguoi)
                .OrderBy(l => l.MaLHP)
                .ThenBy(l => l.Thu)
                .ThenBy(l => l.TietBatDau)
                .ToListAsync();

            var dsLichRutGon = new List<LichRutGonDto>();
            foreach (var l in tatCaLich)
            {
                string phong = l.Phong ?? "chưa có phòng";
                dsLichRutGon.Add(new LichRutGonDto
                {
                    MaLich = l.MaLich,
                    MoTa = $"{l.MaLHP} | {GioVietNam.TenThu(l.Thu)} | tiết {l.TietBatDau}–{l.TietKetThuc} | {phong}"
                });
            }

            return new TrangBuoiHocDto
            {
                Ngay = ngay,
                HomNay = GioVietNam.HomNay(),
                LichTrongNgay = lichTrongNgay,
                TatCaLich = dsLichRutGon
            };
        }

        // Tạo buổi học cho một lịch vào một ngày (một lịch chỉ có một buổi mỗi ngày)
        public async Task<KetQuaThaoTac> TaoBuoiAsync(NguoiThucHien nguoi, int maLich, DateOnly ngay)
        {
            bool coLich = await LichCuaNguoi(nguoi).AnyAsync(l => l.MaLich == maLich);
            if (!coLich)
            {
                return KetQuaThaoTac.Loi("Không tìm thấy lịch dạy hoặc bạn không phụ trách lớp này.");
            }

            var daCo = await _db.BuoiHocs.FirstOrDefaultAsync(b => b.MaLich == maLich && b.Ngay == ngay);
            if (daCo != null)
            {
                return KetQuaThaoTac.Ok("Buổi học đã có sẵn.", daCo.MaBuoiHoc);
            }

            var buoi = new BuoiHoc();
            buoi.MaLich = maLich;
            buoi.Ngay = ngay;
            buoi.TrangThai = TrangThaiBuoiHoc.ChuaMo;

            _db.BuoiHocs.Add(buoi);
            await _db.SaveChangesAsync();
            return KetQuaThaoTac.Ok($"Đã tạo buổi học ngày {ngay:dd/MM/yyyy}.", buoi.MaBuoiHoc);
        }

        // Mở điểm danh cho lịch + ngày (tự tạo buổi nếu chưa có)
        public async Task<KetQuaThaoTac> MoDiemDanhAsync(NguoiThucHien nguoi, int maLich, DateOnly ngay, TimeOnly? gioMo, int mocDiMuonPhut)
        {
            if (mocDiMuonPhut < 0 || mocDiMuonPhut > MocDiMuonToiDa)
            {
                return KetQuaThaoTac.Loi($"Mốc đi muộn phải từ 0 đến {MocDiMuonToiDa} phút.");
            }

            DateTime now = GioVietNam.BayGio();
            if (ngay != DateOnly.FromDateTime(now))
            {
                return KetQuaThaoTac.Loi("Chỉ mở điểm danh được cho buổi học của hôm nay.");
            }

            var lich = await LichCuaNguoi(nguoi).FirstOrDefaultAsync(l => l.MaLich == maLich);
            if (lich == null)
            {
                return KetQuaThaoTac.Loi("Không tìm thấy lịch dạy hoặc bạn không phụ trách lớp này.");
            }
            if (string.IsNullOrWhiteSpace(lich.Phong))
            {
                return KetQuaThaoTac.Loi("Lịch học chưa có phòng nên thiết bị không thể nhận điểm danh.");
            }

            var buoi = await _db.BuoiHocs.FirstOrDefaultAsync(b => b.MaLich == maLich && b.Ngay == ngay);
            if (buoi != null && buoi.TrangThai == TrangThaiBuoiHoc.DangMo)
            {
                return KetQuaThaoTac.Ok("Buổi học đang mở điểm danh.", buoi.MaBuoiHoc);
            }
            if (buoi != null && buoi.TrangThai == TrangThaiBuoiHoc.DaDong)
            {
                return KetQuaThaoTac.Loi("Buổi học đã đóng điểm danh, không thể mở lại.");
            }

            // Chặn hai buổi đang mở cùng lúc trên cùng một phòng (mục 7)
            var buoiTrung = await _db.BuoiHocs
                .Include(b => b.LichHoc)
                .FirstOrDefaultAsync(b => b.TrangThai == TrangThaiBuoiHoc.DangMo && b.LichHoc.Phong == lich.Phong);
            if (buoiTrung != null)
            {
                return KetQuaThaoTac.Loi(
                    $"Phòng {lich.Phong} đang có buổi #{buoiTrung.MaBuoiHoc} ({buoiTrung.LichHoc.MaLHP}, ngày {buoiTrung.Ngay:dd/MM}) mở điểm danh. Hãy đóng buổi đó trước.");
            }

            // Chưa có buổi → tạo mới
            if (buoi == null)
            {
                buoi = new BuoiHoc();
                buoi.MaLich = maLich;
                buoi.Ngay = ngay;
                _db.BuoiHocs.Add(buoi);
            }

            // Giờ bắt đầu tính: giờ GV nhập, hoặc giờ hiện tại (bỏ phần giây)
            if (gioMo != null)
            {
                buoi.NgayMo = ngay.ToDateTime(gioMo.Value);
            }
            else
            {
                buoi.NgayMo = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
            }
            buoi.MocDiMuonPhut = mocDiMuonPhut;
            buoi.NgayDong = null;
            buoi.TrangThai = TrangThaiBuoiHoc.DangMo;
            await _db.SaveChangesAsync();

            string thongBaoMo = $"Đã mở điểm danh phòng {lich.Phong}: tính giờ từ {buoi.NgayMo:HH:mm}, quá {mocDiMuonPhut} phút là đi muộn.";
            await GhiLogDiemDanhAsync(nguoi, HanhDongDiemDanh.Mo, buoi.MaBuoiHoc, lich.Phong, thongBaoMo);
            return KetQuaThaoTac.Ok(thongBaoMo, buoi.MaBuoiHoc);
        }

        // Đổi giờ bắt đầu tính / mốc đi muộn, rồi phân loại lại các lượt đã chạm
        public async Task<KetQuaThaoTac> CaiGioAsync(NguoiThucHien nguoi, int maBuoiHoc, TimeOnly gioMo, int mocDiMuonPhut)
        {
            if (mocDiMuonPhut < 0 || mocDiMuonPhut > MocDiMuonToiDa)
            {
                return KetQuaThaoTac.Loi($"Mốc đi muộn phải từ 0 đến {MocDiMuonToiDa} phút.");
            }

            var buoi = await BuoiCuaNguoi(nguoi)
                .Include(b => b.LichHoc)
                .FirstOrDefaultAsync(b => b.MaBuoiHoc == maBuoiHoc);
            if (buoi == null)
            {
                return KetQuaThaoTac.Loi("Không tìm thấy buổi học hoặc bạn không phụ trách lớp này.");
            }
            if (buoi.TrangThai == TrangThaiBuoiHoc.DaDong)
            {
                return KetQuaThaoTac.Loi("Buổi học đã đóng, không thể đổi giờ.");
            }

            DateTime gioMoMoi = buoi.Ngay.ToDateTime(gioMo);
            buoi.NgayMo = gioMoMoi;
            buoi.MocDiMuonPhut = mocDiMuonPhut;

            // Phân loại lại những người đã chạm theo giờ mới
            DateTime hanCoMat = gioMoMoi.AddMinutes(mocDiMuonPhut);
            var dsDaCham = await _db.DiemDanhs
                .Where(d => d.MaBuoiHoc == maBuoiHoc && d.ThoiGianCham != null)
                .ToListAsync();
            foreach (var d in dsDaCham)
            {
                if (d.ThoiGianCham <= hanCoMat)
                {
                    d.TrangThai = TrangThaiDiemDanh.CoMat;
                }
                else
                {
                    d.TrangThai = TrangThaiDiemDanh.DiMuon;
                }
            }

            await _db.SaveChangesAsync();
            await GuiSignalRAsync(maBuoiHoc, DiemDanhHub.SuKienCapNhat, new { maBuoiHoc });

            string thongBao = $"Đã cài giờ: tính từ {gioMo:HH:mm}, mốc đi muộn {mocDiMuonPhut} phút";
            if (dsDaCham.Count > 0)
            {
                thongBao += $"; đã phân loại lại {dsDaCham.Count} lượt chạm.";
            }
            else
            {
                thongBao += ".";
            }
            await GhiLogDiemDanhAsync(nguoi, HanhDongDiemDanh.CaiGio, maBuoiHoc, buoi.LichHoc.Phong, thongBao);
            return KetQuaThaoTac.Ok(thongBao, maBuoiHoc);
        }

        // Đóng điểm danh: chuyển trạng thái Đã đóng, đánh Vắng cho SV đã đăng ký mà chưa chạm
        public async Task<KetQuaThaoTac> DongDiemDanhAsync(NguoiThucHien nguoi, int maBuoiHoc)
        {
            var buoi = await BuoiCuaNguoi(nguoi)
                .Include(b => b.LichHoc)
                .FirstOrDefaultAsync(b => b.MaBuoiHoc == maBuoiHoc);
            if (buoi == null)
            {
                return KetQuaThaoTac.Loi("Không tìm thấy buổi học hoặc bạn không phụ trách lớp này.");
            }
            if (buoi.TrangThai != TrangThaiBuoiHoc.DangMo)
            {
                return KetQuaThaoTac.Loi("Buổi học không ở trạng thái đang mở điểm danh.");
            }

            // Transaction: đóng buổi và ghi vắng phải cùng thành công (hoặc cùng thất bại)
            using var transaction = await _db.Database.BeginTransactionAsync();

            buoi.TrangThai = TrangThaiBuoiHoc.DaDong;
            buoi.NgayDong = GioVietNam.BayGio();

            // MSSV đã có bản ghi điểm danh trong buổi này
            List<string> mssvDaCo = await _db.DiemDanhs
                .Where(d => d.MaBuoiHoc == maBuoiHoc)
                .Select(d => d.MSSV)
                .ToListAsync();

            // MSSV đã đăng ký lớp học phần nhưng chưa có bản ghi → vắng
            List<string> mssvVang = await _db.DangKyHocPhans
                .Where(dk => dk.MaLHP == buoi.LichHoc.MaLHP && !mssvDaCo.Contains(dk.MSSV))
                .Select(dk => dk.MSSV)
                .ToListAsync();

            foreach (string mssv in mssvVang)
            {
                var vang = new DiemDanh();
                vang.MaBuoiHoc = maBuoiHoc;
                vang.MSSV = mssv;
                vang.ThoiGianCham = null;
                vang.TrangThai = TrangThaiDiemDanh.Vang;
                vang.MaTB = null;
                _db.DiemDanhs.Add(vang);
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            await GuiSignalRAsync(maBuoiHoc, DiemDanhHub.SuKienDaDong, new { maBuoiHoc });

            string thongBaoDong = $"Đã đóng điểm danh. {mssvVang.Count} sinh viên bị đánh vắng.";
            await GhiLogDiemDanhAsync(nguoi, HanhDongDiemDanh.Dong, maBuoiHoc, buoi.LichHoc.Phong, thongBaoDong);
            return KetQuaThaoTac.Ok(thongBaoDong, maBuoiHoc);
        }

        public async Task<KetQuaThaoTac> XoaBuoiHocAsync(NguoiThucHien nguoi, int maBuoiHoc)
        {
            var buoi = await BuoiCuaNguoi(nguoi)
                .FirstOrDefaultAsync(b => b.MaBuoiHoc == maBuoiHoc);
            if (buoi == null)
                return KetQuaThaoTac.Loi("Không tìm thấy buổi học hoặc bạn không phụ trách lớp này.");
            if (buoi.TrangThai == TrangThaiBuoiHoc.DangMo)
                return KetQuaThaoTac.Loi("Không thể xóa buổi đang mở điểm danh. Hãy đóng trước.");

            _db.DiemDanhs.RemoveRange(_db.DiemDanhs.Where(d => d.MaBuoiHoc == maBuoiHoc));
            _db.BuoiHocs.Remove(buoi);
            await _db.SaveChangesAsync();
            return KetQuaThaoTac.Ok("Đã xóa buổi học và dữ liệu điểm danh liên quan.", maBuoiHoc);
        }

        // Hàm hỗ trợ

        // Kiểm tra giờ chạm có nằm trong khung giờ của buổi học không.
        // Hợp lệ → trả về null; không hợp lệ → trả về lý do (gửi về ESP32).
        private static string? KiemTraKhungGio(BuoiHoc buoi, DateTime now)
        {
            if (DateOnly.FromDateTime(now) != buoi.Ngay)
            {
                return "Buổi đang mở không phải hôm nay";
            }

            // Giờ bắt đầu nhận: giờ mở điểm danh (hoặc đầu tiết đầu) trừ đi số phút cho chạm sớm
            DateTime gioMo = buoi.NgayMo ?? buoi.Ngay.ToDateTime(buoi.LichHoc.TietBatDauNav.GioBatDau);
            DateTime batDauNhan = gioMo.AddMinutes(-SoPhutChamSom);
            if (now < batDauNhan)
            {
                return $"Chưa đến giờ điểm danh ({gioMo:HH:mm})";
            }

            // Giờ kết thúc nhận: hết tiết cuối của buổi học
            DateTime hetGio = buoi.Ngay.ToDateTime(buoi.LichHoc.TietKetThucNav.GioKetThuc);
            if (now > hetGio)
            {
                return $"Đã hết giờ học ({hetGio:HH:mm})";
            }
            return null;
        }

        // Ghi log loại DiemDanh (mở / đóng / cài giờ) kèm người thực hiện
        private async Task GhiLogDiemDanhAsync(NguoiThucHien nguoi, string hanhDong, int maBuoiHoc, string? phong, string noiDung)
        {
            var log = new Log();
            log.LoaiLog = LoaiLog.DiemDanh;
            log.ThoiGian = GioVietNam.BayGio();
            log.HanhDong = hanhDong;
            log.NoiDung = noiDung;
            log.MaND = nguoi.MaND;
            log.MaBuoiHoc = maBuoiHoc;
            log.Phong = phong;
            await GhiLogAsync(log);
        }

        // Lưu một dòng vào bảng Logs. Lỗi ghi log chỉ ghi ra console, không làm hỏng thao tác chính.
        private async Task GhiLogAsync(Log log)
        {
            // Cột NoiDung tối đa 300 ký tự
            if (log.NoiDung != null && log.NoiDung.Length > 300)
            {
                log.NoiDung = log.NoiDung.Substring(0, 300);
            }

            try
            {
                _db.Logs.Add(log);
                await _db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _db.Entry(log).State = EntityState.Detached;
                _logger.LogWarning(ex, "Không ghi được log {LoaiLog} {HanhDong}", log.LoaiLog, log.HanhDong);
            }
        }

        // Gửi sự kiện SignalR tới các trang đang theo dõi buổi học.
        // Lỗi SignalR chỉ ghi log, không làm hỏng thao tác chính.
        private async Task GuiSignalRAsync(int maBuoiHoc, string tenSuKien, object duLieu)
        {
            try
            {
                string nhom = DiemDanhHub.NhomBuoi(maBuoiHoc);
                await _hub.Clients.Group(nhom).SendAsync(tenSuKien, duLieu);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Không gửi được sự kiện {SuKien} cho buổi {MaBuoiHoc}", tenSuKien, maBuoiHoc);
            }
        }

        private static AttendanceResponse TaoKetQua(string ketQua, string tenSinhVien, string thongBao)
        {
            return new AttendanceResponse
            {
                KetQua = ketQua,
                TenSinhVien = tenSinhVien,
                ThongBao = thongBao
            };
        }

        // SQL Server báo lỗi 2601 / 2627 khi vi phạm unique index / khóa chính
        private static bool LaLoiTrungKhoa(DbUpdateException ex)
        {
            var loiSql = ex.InnerException as SqlException;
            if (loiSql == null)
            {
                return false;
            }
            return loiSql.Number == 2601 || loiSql.Number == 2627;
        }
    }
}
