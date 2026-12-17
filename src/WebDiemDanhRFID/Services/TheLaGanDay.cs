namespace WebDiemDanhRFID.Services
{
    // Ghi nhớ các thẻ CHƯA gán cho sinh viên vừa chạm vào đầu đọc,
    // để quản lý chọn UID khi gán thẻ mà không phải tự đọc mã HEX.
    // Chỉ lưu trong bộ nhớ (khởi động lại app là mất) — đủ dùng cho việc gán thẻ.
    public interface ITheLaGanDay
    {
        void GhiNhan(string uid, string maTB, string? phong, DateTime thoiGian);
        List<TheLa> LayDanhSach();
    }

    public class TheLa
    {
        public string Uid { get; set; } = "";
        public string MaTB { get; set; } = "";
        public string? Phong { get; set; }
        public DateTime ThoiGian { get; set; }
    }

    // Đăng ký Singleton (một đối tượng dùng chung cho cả ứng dụng),
    // nên phải dùng lock vì nhiều request có thể gọi cùng lúc.
    public class TheLaGanDay : ITheLaGanDay
    {
        private const int SoLuongToiDa = 10;     // chỉ giữ 10 thẻ mới nhất
        private const int GiuTrongPhut = 30;     // chỉ hiện thẻ chạm trong vòng 30 phút

        private readonly List<TheLa> _danhSach = new List<TheLa>();
        private readonly object _khoa = new object();

        public void GhiNhan(string uid, string maTB, string? phong, DateTime thoiGian)
        {
            lock (_khoa)
            {
                // Thẻ đã có trong danh sách thì xóa bản cũ, thêm bản mới lên đầu
                _danhSach.RemoveAll(t => t.Uid == uid);
                _danhSach.Insert(0, new TheLa { Uid = uid, MaTB = maTB, Phong = phong, ThoiGian = thoiGian });

                if (_danhSach.Count > SoLuongToiDa)
                {
                    _danhSach.RemoveAt(_danhSach.Count - 1);
                }
            }
        }

        public List<TheLa> LayDanhSach()
        {
            lock (_khoa)
            {
                var ketQua = new List<TheLa>();
                if (_danhSach.Count == 0)
                {
                    return ketQua;
                }

                // So với lần chạm mới nhất (phần tử đầu danh sách)
                DateTime moiNhat = _danhSach[0].ThoiGian;
                foreach (var the in _danhSach)
                {
                    if ((moiNhat - the.ThoiGian).TotalMinutes <= GiuTrongPhut)
                    {
                        ketQua.Add(the);
                    }
                }
                return ketQua;
            }
        }
    }
}
