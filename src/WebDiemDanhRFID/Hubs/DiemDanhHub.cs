using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Hubs
{
    // SignalR hub điểm danh realtime
    [Authorize(Roles = "GiangVien,QuanLy")]
    public class DiemDanhHub : Hub
    {
        public const string TenSuKien = "DiemDanhMoi";
        public const string SuKienCapNhat = "BuoiCapNhat";
        public const string SuKienDaDong = "BuoiDaDong";

        private readonly IDiemDanhService _diemDanhService;

        public DiemDanhHub(IDiemDanhService diemDanhService)
        {
            _diemDanhService = diemDanhService;
        }

        public static string NhomBuoi(int maBuoiHoc) => $"buoi-{maBuoiHoc}";

        public async Task ThamGiaBuoi(int maBuoiHoc)
        {
            // Kiểm tra quyền theo dõi buổi
            if (Context.User!.HasClaim(TaiKhoanService.ClaimPhaiDoiMatKhau, "1"))
                throw new HubException("Hãy đổi mật khẩu mặc định trước khi sử dụng.");
            var nguoi = Context.User!.LayNguoiThucHien();
            if (!await _diemDanhService.CoQuyenVoiBuoiAsync(nguoi, maBuoiHoc))
                throw new HubException("Bạn không có quyền theo dõi buổi học này.");
            await Groups.AddToGroupAsync(Context.ConnectionId, NhomBuoi(maBuoiHoc));
        }

        public Task RoiBuoi(int maBuoiHoc) =>
            Groups.RemoveFromGroupAsync(Context.ConnectionId, NhomBuoi(maBuoiHoc));
    }
}
