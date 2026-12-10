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

        [AllowAnonymous] // TODO(SECURITY): endpoint cho booth, thay bang xac thuc booth (API key) truoc khi len production
        [HttpGet]
        public IActionResult GetSetting()
        {
            var result = _settingService.GetAll();
            return ToActionResult(result);
        }

        [AllowAnonymous] // TODO(SECURITY): endpoint cho booth, thay bang xac thuc booth (API key) truoc khi len production
        [HttpGet("{id}")]
        public IActionResult GetSettingById(int id)
        {
            var result = _settingService.GetById(id);
            return ToActionResult(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateSetting([FromBody] CreateSettingDto dto)
        {
            var result = await _settingService.CreateAsync(dto);
            return ToActionResult(result);
        }

        // Admin đổi cấu hình cho booth ngay lập tức: lưu gán setting + đẩy qua WebSocket (event "SettingChanged")
        [HttpPost("{id}/push")]
        public async Task<IActionResult> PushSetting(int id, [FromBody] PushSettingDto dto)
        {
            var result = await _settingService.PushSettingAsync(id, dto);
            return ToActionResult(result);
        }

        [AllowAnonymous] // TODO(SECURITY): endpoint cho booth, thay bang xac thuc booth (API key) truoc khi len production
        [HttpPost("booth-info")]
        public async Task<IActionResult> BoothInfo([FromBody] CreateSettingLogDto dto)
        {
            var result = await _settingService.BoothInfor(dto);
            return ToActionResult(result);
        }
    }
}