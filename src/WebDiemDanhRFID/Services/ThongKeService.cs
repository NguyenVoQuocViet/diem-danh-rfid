using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Data;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Services
{
    // Thống kê / báo cáo chuyên cần.
    public class ThongKeService : IThongKeService
    {
        private readonly AppDbContext _db;

        public ThongKeService(AppDbContext db)
        {
            _db = db;
        }

        // Chuyên cần của sinh viên
        public async Task<TrangChuyenCanDto?> LayChuyenCanSinhVienAsync(string mssv, string? maLHP)
        {
            var sinhVien = await _db.SinhViens.AsNoTracking().FirstOrDefaultAsync(s => s.MSSV == mssv);
            if (sinhVien == null)
            {
                return null;
            }

            // FromSqlInterpolated tự biến {mssv} thành tham số SQL (@p0) → chống SQL injection
            List<ChuyenCanLopHocPhan> danhSachLop = await _db.ChuyenCanLopHocPhans
                .FromSqlInterpolated($"EXEC dbo.sp_ChuyenCan_SinhVien @MSSV = {mssv}")
                .ToListAsync();

            // Chỉ lọc theo lớp sinh viên có đăng ký; giá trị lạ trên URL → xem tất cả
            string? lopLoc = null;
            foreach (var lop in danhSachLop)
            {
                if (lop.MaLHP == maLHP)
                {
                    lopLoc = lop.MaLHP;
                }
            }

            List<LichSuDiemDanh> lichSu = await _db.LichSuDiemDanhs
                .FromSqlInterpolated($"EXEC dbo.sp_LichSuDiemDanh_SinhVien @MSSV = {mssv}, @MaLHP = {lopLoc}")
                .ToListAsync();

            return new TrangChuyenCanDto
            {
                MSSV = sinhVien.MSSV,
                HoTen = sinhVien.HoTen,
                MaLop = sinhVien.MaLop ?? "",
                DanhSachLop = danhSachLop,
                LichSu = lichSu,
                MaLHPDangLoc = lopLoc
            };
        }
    

        // Thống kê theo lớp học phần (giảng viên / quản lý)
        public async Task<List<ThongKeLopHocPhan>> LayThongKeCacLopAsync(NguoiThucHien nguoi)
        {
            string? maGV = LayMaGVDeLoc(nguoi);
            string? maLHP = null;

            return await _db.ThongKeLopHocPhans
                .FromSqlInterpolated($"EXEC dbo.sp_ThongKe_LopHocPhan @MaGV = {maGV}, @MaLHP = {maLHP}")
                .ToListAsync();
        }

        public async Task<ThongKeChiTietDto?> LayThongKeChiTietAsync(NguoiThucHien nguoi, string? maLHP, bool coChiTiet)
        {
            // Không có mã lớp thì SP sẽ trả mọi lớp → chặn trước
            if (string.IsNullOrWhiteSpace(maLHP))
            {
                return null;
            }

            // Truyền cả MaGV vào SP: giảng viên mở lớp của người khác → SP không trả dòng nào → null
            string? maGV = LayMaGVDeLoc(nguoi);
            List<ThongKeLopHocPhan> lops = await _db.ThongKeLopHocPhans
                .FromSqlInterpolated($"EXEC dbo.sp_ThongKe_LopHocPhan @MaGV = {maGV}, @MaLHP = {maLHP}")
                .ToListAsync();
            if (lops.Count == 0)
            {
                return null;
            }

            var ketQua = new ThongKeChiTietDto();
            ketQua.Lop = lops[0];

            ketQua.SinhViens = await _db.ThongKeSinhViens
                .FromSqlInterpolated($"EXEC dbo.sp_ThongKe_SinhVien_LopHocPhan @MaLHP = {maLHP}")
                .ToListAsync();

            ketQua.BuoiHocs = await _db.ThongKeBuoiHocs
                .FromSqlInterpolated($"EXEC dbo.sp_ThongKe_BuoiHoc_LopHocPhan @MaLHP = {maLHP}")
                .ToListAsync();

            if (coChiTiet)
            {
                ketQua.ChiTiet = await _db.DiemDanhChiTiets
                    .FromSqlInterpolated($"EXEC dbo.sp_DiemDanh_LopHocPhan @MaLHP = {maLHP}")
                    .ToListAsync();
            }

            return ketQua;
        }

        private static string? LayMaGVDeLoc(NguoiThucHien nguoi)
        {
            if (nguoi.LaQuanLy)
            {
                return null;
            }
            return nguoi.MaND;
        }
    }
}
