using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace WebDiemDanhRFID.Data
{
    // Nhận diện lỗi SQL Server
    public static class LoiSql
    {
        // Trùng unique / khóa chính
        public static bool LaTrungKhoa(this DbUpdateException ex) =>
            ex.InnerException is SqlException sql && (sql.Number == 2601 || sql.Number == 2627);

        // Vi phạm khóa ngoại
        public static bool LaViPhamKhoaNgoai(this DbUpdateException ex) =>
            ex.InnerException is SqlException sql && sql.Number == 547;
    }
}
