using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhRFID.Data
{
    // Nhận diện lỗi SQL Server khi SaveChanges để báo lỗi dễ hiểu thay vì trang lỗi 500
    public static class LoiSql
    {
        // 2601/2627: trùng unique index / khóa chính
        public static bool LaTrungKhoa(this DbUpdateException ex) =>
            ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627);

        // 547: vi phạm khóa ngoại (vd. xóa bản ghi còn dữ liệu con tham chiếu)
        public static bool LaViPhamKhoaNgoai(this DbUpdateException ex) =>
            ex.InnerException is SqlException sql && sql.Number == 547;
    }
}
