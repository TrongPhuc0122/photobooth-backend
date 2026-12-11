using Shared.Constants;
using Application.DTOs.Identites;
using API.Security;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shared.Results;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PhotoController : BaseController
    {
        private readonly IPhotoServices _photoService;
        public PhotoController(IPhotoServices photoServices)
        {
            _photoService = photoServices;
        }
        // Chi booth upload anh: xac thuc HMAC (header "Authorization: Bearer <token booth>", moi request 1 token/nonce moi).
        // BoothId lay tu token da xac thuc, khong tin BoothId trong body.
        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPost]
        public async Task<IActionResult> GetImage([FromBody] CreatePhotoDto dto)
        {
            var boothId = Guid.Parse(User.FindFirst(BoothAuthDefaults.BoothIdClaim)!.Value);
            if (dto.BoothId != Guid.Empty && dto.BoothId != boothId)
                return StatusCode(StatusCodes.Status403Forbidden, new { Message = "BoothId không khớp với booth đã xác thực" });
            dto.BoothId = boothId;

            var result = await _photoService.CreatePhoto(dto);
            return ToActionResult(result);
        }

        // Khach tai anh qua token trong QR / link web: khong dang nhap, chan do bang token 96 bit + rate limit.
        // ?download=true => tai ve (attachment), mac dinh hien thi inline cho the <img>.
        [AllowAnonymous]
        [EnableRateLimiting(ShareRateLimit.Photo)]
        [HttpGet("share/{token}")]
        public IActionResult GetSharedPhoto([FromRoute] string token, [FromQuery] bool download = false)
        {
            var result = _photoService.GetSharedPhotoPath(token);
            if (result.ResultType != ServiceResultType.Success)
                return ToActionResult(result);

            Response.Headers.CacheControl = "private, max-age=86400";
            Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            Response.Headers["Referrer-Policy"] = "no-referrer";
            return download
                ? PhysicalFile(result.Data!, "image/png", $"photo-{token[..6]}.png")
                : PhysicalFile(result.Data!, "image/png");
        }

        [Authorize(Policy = Permissions.PhotoRead)]
        [HttpGet("{id}")]
        public async Task<IActionResult> GetPhoto(int id)
        {
            var result = await _photoService.GetPhoto(id);
            return ToActionResult(result);
        }
    }
}
