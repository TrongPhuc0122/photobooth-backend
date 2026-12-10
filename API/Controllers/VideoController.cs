using API.Security;
using Application.DTOs.Identites;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shared.Results;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VideoController : BaseController
    {
        private readonly IVideoService _videoService;
        public VideoController(IVideoService videoService)
        {
            _videoService = videoService;
        }

        // Chi booth upload video: xac thuc HMAC (header "Authorization: Bearer <token booth>", moi request 1 token/nonce moi).
        // BoothId lay tu token da xac thuc, khong tin BoothId trong form.
        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPost]
        [RequestSizeLimit(100_000_000)]
        public async Task<IActionResult> Upload([FromForm] CreateVideoDto dto, IFormFile file)
        {
            var boothId = Guid.Parse(User.FindFirst(BoothAuthDefaults.BoothIdClaim)!.Value);
            if (dto.BoothId != Guid.Empty && dto.BoothId != boothId)
                return StatusCode(StatusCodes.Status403Forbidden, new { Message = "BoothId không khớp với booth đã xác thực" });
            dto.BoothId = boothId;

            if (file == null || file.Length == 0)
            {
                return BadRequest("Thiếu file video");
            }

            await using var stream = file.OpenReadStream();
            var result = await _videoService.UploadAsync(dto, stream);
            return ToActionResult(result);
        }

        // Khach xem/tai video qua token trong QR / link web: khong dang nhap, chan do bang token 96 bit + rate limit.
        // Ho tro Range (the <video> phat/tua). ?download=true => tai ve (attachment).
        [AllowAnonymous]
        [EnableRateLimiting(ShareRateLimit.Video)]
        [HttpGet("share/{token}")]
        public IActionResult GetSharedVideo([FromRoute] string token, [FromQuery] bool download = false)
        {
            var result = _videoService.GetSharedVideoPath(token);
            if (result.ResultType != ServiceResultType.Success)
                return ToActionResult(result);

            Response.Headers.CacheControl = "private, max-age=86400";
            Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            Response.Headers["Referrer-Policy"] = "no-referrer";
            return download
                ? PhysicalFile(result.Data!, "video/mp4", $"video-{token[..6]}.mp4", enableRangeProcessing: true)
                : PhysicalFile(result.Data!, "video/mp4", enableRangeProcessing: true);
        }
    }
}
