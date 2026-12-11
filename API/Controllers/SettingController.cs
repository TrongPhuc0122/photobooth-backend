using Shared.Constants;
using API.Security;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs.Identites;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SettingController : BaseController
    {
        private readonly ISettingService _settingService;

        public SettingController(ISettingService settingService)
        {
            _settingService = settingService;
        }

        [Authorize(AuthenticationSchemes = BoothAuthDefaults.BoothOrUser, Policy = Permissions.SettingRead)]
        [HttpGet]
        public IActionResult GetSetting()
        {
            var result = _settingService.GetAll();
            return ToActionResult(result);
        }

        [Authorize(AuthenticationSchemes = BoothAuthDefaults.BoothOrUser, Policy = Permissions.SettingRead)]
        [HttpGet("{id}")]
        public IActionResult GetSettingById(int id)
        {
            var result = _settingService.GetById(id);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.SettingWrite)]
        [HttpPost]
        public async Task<IActionResult> CreateSetting([FromBody] CreateSettingDto dto)
        {
            var result = await _settingService.CreateAsync(dto);
            return ToActionResult(result);
        }

        // Admin đổi cấu hình cho booth ngay lập tức: lưu gán setting + đẩy qua WebSocket (event "SettingChanged")
        [Authorize(Policy = Permissions.SettingWrite)]
        [HttpPost("{id}/push")]
        public async Task<IActionResult> PushSetting(int id, [FromBody] PushSettingDto dto)
        {
            var result = await _settingService.PushSettingAsync(id, dto);
            return ToActionResult(result);
        }

        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPost("booth-info")]
        public async Task<IActionResult> BoothInfo([FromBody] CreateSettingLogDto dto)
        {
            // BoothId lay tu token, khong tin body (giong BoothHub.ConfirmSetting)
            var boothId = User.GetBoothId()!.Value;
            if (dto.BoothId != Guid.Empty && dto.BoothId != boothId)
                return StatusCode(StatusCodes.Status403Forbidden, new { Message = "BoothId không khớp với booth đã xác thực" });
            dto.BoothId = boothId;
            var result = await _settingService.BoothInfor(dto);
            return ToActionResult(result);
        }
    }
}