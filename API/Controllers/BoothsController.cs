using Shared.Constants;
using API.Security;
using Application.DTOs.Commons;
using Application.DTOs.Identites.Booths;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BoothsController : BaseController
    {
        [Authorize(Policy = Permissions.BoothRead)]
        [HttpGet("options")]
        public IActionResult GetAllOptions()
        {
            var result = _boothsService.GetAllOptions();
            return ToActionResult(result);
        }
        
        private readonly IBoothService _boothsService;

        private readonly IBoothSecretStore _secretStore;

        public BoothsController(IBoothService boothsService, IBoothSecretStore secretStore)
        {
            _boothsService = boothsService;
            _secretStore = secretStore;
        }

        // Cấp (hoặc cấp lại) secret cho booth dùng kênh realtime. Secret chỉ trả về MỘT lần: nhập vào cấu hình booth ngay.
        // Gọi lại sẽ thu hồi secret cũ, booth đang chạy phải cập nhật secret mới.
        [Authorize(Policy = Permissions.BoothSecret)]
        [HttpPost("{boothId:Guid}/secret")]
        public async Task<IActionResult> RotateSecret([FromRoute] Guid boothId)
        {
            try
            {
                var secret = await _secretStore.RotateAsync(boothId);
                return Ok(new { boothId, secret });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { Message = $"Booth {boothId} không tồn tại" });
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(500, new { ex.Message });
            }
        }
        #region Booths
        [Authorize(Policy = Permissions.BoothRead)]
        [HttpGet]
        public IActionResult GetAll([FromQuery] BoothQueryParameters parameters)
        {
            var result = _boothsService.GetAll(parameters);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BoothRead)]
        [HttpGet("{boothId:Guid}")]
        public IActionResult GetById([FromRoute] Guid boothId)
        {
            var result = _boothsService.GetById(boothId);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BoothWrite)]
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateBoothDto model)
        {
            var result = await _boothsService.CreateAsync(model);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BoothWrite)]
        [HttpPut("{boothId:Guid}")]
        public async Task<IActionResult> Update([FromRoute] Guid boothId, [FromBody] CreateBoothDto model)
        {
            var result = await _boothsService.UpdateAsync(boothId, model);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BoothDelete)]
        [HttpDelete("{boothId:Guid}")]
        public async Task<IActionResult> Delete([FromRoute] Guid boothId)
        {
            var result = await _boothsService.SoftDelete(boothId);
            return ToActionResult(result);
        }
        #endregion

        #region  BoothError
        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPost("{boothId:Guid}/error")]
        public async Task<IActionResult> CreateError(Guid boothId, [FromBody] CreateBoothErrorDto dto)
        {
            if (ForbidOtherBooth(boothId) is { } forbid) return forbid;
            var result = await _boothsService.CreateError(boothId, dto);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BoothRead)]
        [HttpGet("{boothId:Guid}/errors")]
        public IActionResult GetErrors([FromRoute] Guid boothId, [FromQuery] CommonQueryParameters parameters, [FromQuery] bool activeOnly = false)
        {
            if (activeOnly)
            {
                var result = _boothsService.GetActiveErrors(boothId, parameters);
                return ToActionResult(result);
            }
            else
            {
                var result = _boothsService.GetAllErrors(boothId, parameters);
                return ToActionResult(result);
            }
        }

        [Authorize(Policy = Permissions.BoothMaintain)]
        [HttpPut("error/fix")]
        public async Task<IActionResult> FixError([FromQuery] Guid boothId, [FromQuery] string cause)
        {
            var result = await _boothsService.FixError(boothId, cause);
            return ToActionResult(result);
        }
        #endregion

        #region  BoothsResources
        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPut("{boothId:Guid}/resources")]
        public async Task<IActionResult> UpdateResources(Guid boothId, [FromQuery] int? paper, [FromQuery] int? ribbon)
        {
            if (ForbidOtherBooth(boothId) is { } forbid) return forbid;
            var result = await _boothsService.UpdateResources(boothId, paper, ribbon);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.BoothMaintain)]
        [HttpPut("{boothId:GUid}/resources/storage")]
        public async Task<IActionResult> SetBoothStorage(Guid boothId, [FromQuery] int? paperMax, [FromQuery] int? ribbonMax)
        {
            var result = await _boothsService.SetBoothStorage(boothId, paperMax, ribbonMax);
            return ToActionResult(result);
        }
        #endregion

        #region BoothHealth
        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPost("{boothId:Guid}/heartbeat")]
        public async Task<IActionResult> GetHeartBeat (Guid boothId)
        {
            if (ForbidOtherBooth(boothId) is { } forbid) return forbid;
            var result = await _boothsService.GetHeartBeat(boothId);
            return ToActionResult(result);
        }
        #endregion

        #region BoothSetting
        
        #endregion
    }
}
