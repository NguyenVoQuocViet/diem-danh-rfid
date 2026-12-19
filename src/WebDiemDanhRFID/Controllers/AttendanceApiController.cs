using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WebDiemDanhRFID.Dtos;
using WebDiemDanhRFID.Services;

namespace WebDiemDanhRFID.Controllers
{
    // API cho ESP32
    [ApiController]
    [Route("api/attendance")]
    [AllowAnonymous]
    public class AttendanceApiController : ControllerBase
    {
        private readonly IDiemDanhService _diemDanhService;

        public AttendanceApiController(IDiemDanhService diemDanhService)
        {
            _diemDanhService = diemDanhService;
        }

        // POST /api/attendance
        [HttpPost]
        public async Task<ActionResult<AttendanceResponse>> Post([FromBody] AttendanceRequest request)
        {
            var ketQua = await _diemDanhService.XuLyChamTheAsync(request.Uid, request.DeviceId);
            return Ok(ketQua);
        }
    }
}
