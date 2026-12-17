using Microsoft.EntityFrameworkCore;
using WebDiemDanhRFID.Models;

namespace WebDiemDanhRFID.Data
{
    // Map vào database DiemDanhRFID_DB ĐÃ TỒN TẠI (tạo bằng DiemDanhRFID.sql).
    // KHÔNG dùng migration để tạo/ghi đè bảng.
    // Khóa chính, khóa ngoại, unique index khai báo bằng annotation trong Models.
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Tiet> Tiets => Set<Tiet>();
        public DbSet<Lop> Lops => Set<Lop>();
        public DbSet<SinhVien> SinhViens => Set<SinhVien>();
        public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>();
        public DbSet<ThietBi> ThietBis => Set<ThietBi>();
        public DbSet<HocPhan> HocPhans => Set<HocPhan>();
        public DbSet<LopHocPhan> LopHocPhans => Set<LopHocPhan>();
        public DbSet<LichHoc> LichHocs => Set<LichHoc>();
        public DbSet<DangKyHocPhan> DangKyHocPhans => Set<DangKyHocPhan>();
        public DbSet<BuoiHoc> BuoiHocs => Set<BuoiHoc>();
        public DbSet<DiemDanh> DiemDanhs => Set<DiemDanh>();
        public DbSet<Log> Logs => Set<Log>();

        // Kết quả stored procedure (keyless entity, không phải bảng) — xem sql/stored-procedures.sql
        public DbSet<ChuyenCanLopHocPhan> ChuyenCanLopHocPhans => Set<ChuyenCanLopHocPhan>();
        public DbSet<LichSuDiemDanh> LichSuDiemDanhs => Set<LichSuDiemDanh>();
        public DbSet<ThongKeLopHocPhan> ThongKeLopHocPhans => Set<ThongKeLopHocPhan>();
        public DbSet<ThongKeSinhVien> ThongKeSinhViens => Set<ThongKeSinhVien>();
        public DbSet<ThongKeBuoiHoc> ThongKeBuoiHocs => Set<ThongKeBuoiHoc>();
        public DbSet<DiemDanhChiTiet> DiemDanhChiTiets => Set<DiemDanhChiTiet>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // HasNoKey: không có khóa chính; ToView(null): không gắn với bảng/view nào,
            // chỉ dùng để nhận dữ liệu từ FromSql("EXEC ...").
            modelBuilder.Entity<ChuyenCanLopHocPhan>().HasNoKey().ToView(null);
            modelBuilder.Entity<LichSuDiemDanh>().HasNoKey().ToView(null);
            modelBuilder.Entity<ThongKeLopHocPhan>().HasNoKey().ToView(null);
            modelBuilder.Entity<ThongKeSinhVien>().HasNoKey().ToView(null);
            modelBuilder.Entity<ThongKeBuoiHoc>().HasNoKey().ToView(null);
            modelBuilder.Entity<DiemDanhChiTiet>().HasNoKey().ToView(null);

            // Mọi FK trong DB là NO ACTION → không cho EF xóa dây chuyền
            foreach (var fk in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
                fk.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}
