using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // API cho ESP32. Controller chỉ nhận request và gọi service.
    // Mọi kết quả nghiệp vụ (kể cả the_la, ngoai_gio...) đều trả HTTP 200
    // vì firmware chỉ đọc JSON khi code == 200.
    [ApiController]
    [Route("api/attendance")]
    [AllowAnonymous]   // ESP32 không đăng nhập
    public class AttendanceApiController : ControllerBase
    {
        private readonly IDiemDanhService _diemDanhService;

        public AttendanceApiController(IDiemDanhService diemDanhService)
        {
            _diemDanhService = diemDanhService;
        }

        // POST /api/attendance   body: { "uid": "...", "deviceId": "..." }
        [HttpPost]
        public async Task<ActionResult<AttendanceResponse>> Post([FromBody] AttendanceRequest request)
        {
            var ketQua = await _diemDanhService.XuLyChamTheAsync(request.Uid, request.DeviceId);
            return Ok(ketQua);
        }
    }
}
