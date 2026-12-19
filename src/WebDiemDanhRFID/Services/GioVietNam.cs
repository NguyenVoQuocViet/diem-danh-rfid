namespace WebDiemDanhRFID.Services
{
    // Lấy giờ Việt Nam (UTC+7), dùng thay DateTime.Now vì server chạy UTC
    public static class GioVietNam
    {
        private static readonly TimeZoneInfo MuiGioVietNam = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");

        // Giờ hiện tại ở Việt Nam
        public static DateTime BayGio()
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, MuiGioVietNam);
        }

        // Ngày hôm nay ở Việt Nam
        public static DateOnly HomNay()
        {
            return DateOnly.FromDateTime(BayGio());
        }

        // Đổi ngày sang giá trị cột Thu trong bảng LichHocs: Thứ 2 = 2, ..., Thứ 7 = 7, Chủ nhật = 8
        public static int LayThu(DateOnly ngay)
        {
            if (ngay.DayOfWeek == DayOfWeek.Sunday)
            {
                return 8;
            }
            // DayOfWeek: Monday = 1, Tuesday = 2, ... nên cộng thêm 1
            return (int)ngay.DayOfWeek + 1;
        }

        // Tên thứ để hiển thị
        public static string TenThu(int thu)
        {
            if (thu == 8)
            {
                return "Chủ nhật";
            }
            return "Thứ " + thu;
        }
    }
}
