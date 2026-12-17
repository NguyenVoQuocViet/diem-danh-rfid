using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Services
{
    public class NhatKyService : INhatKyService
    {
        public const int SoDongMoiTrang = 50;
        public const int SoNamLuuLog = 1;   // log cũ hơn 1 năm bị xóa tự động

        private readonly AppDbContext _db;

        public NhatKyService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<TrangNhatKyDto> LayDanhSachAsync(LoaiLog loai, DateOnly? ngay, string? tim, int trang)
        {
            var ketQua = new TrangNhatKyDto();
            ketQua.Loai = loai;
            ketQua.Ngay = ngay;
            ketQua.Tim = tim;

            ketQua.SoLogQuetThe = await _db.Logs.CountAsync(l => l.LoaiLog == LoaiLog.QuetThe);
            ketQua.SoLogDiemDanh = await _db.Logs.CountAsync(l => l.LoaiLog == LoaiLog.DiemDanh);

            // Lọc theo loại, ngày, chuỗi tìm (điều kiện nào để trống thì bỏ qua)
            IQueryable<Log> truyVan = _db.Logs.AsNoTracking().Where(l => l.LoaiLog == loai);
            if (ngay != null)
            {
                DateTime tuLuc = ngay.Value.ToDateTime(TimeOnly.MinValue);
                DateTime denLuc = tuLuc.AddDays(1);
                truyVan = truyVan.Where(l => l.ThoiGian >= tuLuc && l.ThoiGian < denLuc);
            }
            if (!string.IsNullOrWhiteSpace(tim))
            {
                string chuoiTim = tim.Trim().ToUpper();
                truyVan = truyVan.Where(l => l.Uid == chuoiTim || l.MSSV == chuoiTim || l.MaTB == chuoiTim || l.MaND == chuoiTim);
            }

            // Phân trang: 50 dòng mỗi trang, mới nhất lên đầu
            ketQua.TongSo = await truyVan.CountAsync();
            ketQua.SoTrang = (ketQua.TongSo + SoDongMoiTrang - 1) / SoDongMoiTrang;   // làm tròn lên
            if (ketQua.SoTrang < 1)
            {
                ketQua.SoTrang = 1;
            }
            ketQua.Trang = trang;
            if (ketQua.Trang < 1)
            {
                ketQua.Trang = 1;
            }
            if (ketQua.Trang > ketQua.SoTrang)
            {
                ketQua.Trang = ketQua.SoTrang;
            }

            ketQua.DanhSach = await truyVan
                .OrderByDescending(l => l.MaLog)
                .Skip((ketQua.Trang - 1) * SoDongMoiTrang)
                .Take(SoDongMoiTrang)
                .ToListAsync();
            return ketQua;
        }

        public async Task<Log?> LayChiTietAsync(int maLog)
        {
            return await _db.Logs.AsNoTracking().FirstOrDefaultAsync(l => l.MaLog == maLog);
        }

        public async Task<bool> XoaAsync(int maLog)
        {
            var log = await _db.Logs.FindAsync(maLog);
            if (log == null)
            {
                return false;
            }
            _db.Logs.Remove(log);
            await _db.SaveChangesAsync();
            return true;
        }

        public async Task<int> XoaLogCuAsync()
        {
            DateTime moc = GioVietNam.BayGio().AddYears(-SoNamLuuLog);
            // ExecuteDeleteAsync: chạy thẳng câu DELETE ... WHERE ThoiGian < @moc trong SQL,
            // không cần nạp từng dòng lên rồi mới xóa
            return await _db.Logs.Where(l => l.ThoiGian < moc).ExecuteDeleteAsync();
        }
    }
}
