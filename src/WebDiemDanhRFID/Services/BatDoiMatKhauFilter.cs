using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WebDiemDanhRFID.Services
{
    // Bộ lọc chạy TRƯỚC mọi action của controller (đăng ký trong Program.cs).
    // Người dùng đăng nhập bằng mật khẩu mặc định có claim "PhaiDoiMatKhau"
    // → chỉ được vào trang Đổi mật khẩu / Đăng xuất; trang khác đều bị chuyển về Đổi mật khẩu.
    public class BatDoiMatKhauFilter : IActionFilter
    {
        private static readonly string[] ActionDuocPhep = { "DoiMatKhau", "DangXuat", "DangNhap", "TuChoi" };

        public void OnActionExecuting(ActionExecutingContext context)
        {
            var user = context.HttpContext.User;

            // Chưa đăng nhập hoặc không cần đổi mật khẩu → cho qua
            if (!user.HasClaim(TaiKhoanService.ClaimPhaiDoiMatKhau, "1"))
            {
                return;
            }

            // Trang công khai ([AllowAnonymous]) → cho qua
            foreach (var item in context.ActionDescriptor.EndpointMetadata)
            {
                if (item is IAllowAnonymous)
                {
                    return;
                }
            }

            // Các action được phép → cho qua
            string tenAction = context.RouteData.Values["action"]?.ToString() ?? "";
            foreach (var action in ActionDuocPhep)
            {
                if (string.Equals(action, tenAction, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            // Còn lại → chuyển về trang đổi mật khẩu
            context.Result = new RedirectToActionResult("DoiMatKhau", "TaiKhoan", null);
        }

        public void OnActionExecuted(ActionExecutedContext context)
        {
            // Không cần xử lý gì sau khi action chạy
        }
    }
}
