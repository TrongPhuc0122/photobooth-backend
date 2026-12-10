using System.IO.Compression;
using API.Security;
using API.Streaming;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Net.Http.Headers;
using Shared.Results;

namespace API.Controllers
{
    // Phien chup = 1 hoa don: anh cuoi (api/Photo) + video (api/Video) + anh/clip goc (api/Session/files).
    // Khach quet 1 QR /session?Search={token} => xem tung file va tai zip ca phien.
    [ApiController]
    [Route("api/[controller]")]
    public class SessionController : BaseController
    {
        private const long MaxUploadBytes = 500_000_000;

        private readonly ISessionService _sessionService;
        public SessionController(ISessionService sessionService)
        {
            _sessionService = sessionService;
        }

        // Booth upload anh / clip goc cua phien (multipart: invoiceCode + files[]). Goi nhieu lan duoc.
        // Xac thuc HMAC giong POST api/Photo; BoothId lay tu token.
        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPost("files")]
        [RequestSizeLimit(MaxUploadBytes)]
        [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
        public async Task<IActionResult> UploadFiles([FromForm] string invoiceCode, [FromForm] List<IFormFile> files)
        {
            var boothId = Guid.Parse(User.FindFirst(BoothAuthDefaults.BoothIdClaim)!.Value);
            var result = await _sessionService.AddFilesAsync(boothId, invoiceCode, files);
            return ToActionResult(result);
        }

        // Trang web cua khach: danh sach anh cuoi, video, anh/clip goc va link zip
        [AllowAnonymous]
        [EnableRateLimiting(ShareRateLimit.Session)]
        [HttpGet("share/{token}")]
        public IActionResult GetShare([FromRoute] string token)
        {
            SetPrivateHeaders();
            return ToActionResult(_sessionService.GetShare(token));
        }

        // 1 anh / clip goc (xem truoc tren trang web). ?download=true => tai ve
        [AllowAnonymous]
        [EnableRateLimiting(ShareRateLimit.Video)]
        [HttpGet("share/{token}/files/{fileId:int}")]
        public IActionResult GetFile([FromRoute] string token, [FromRoute] int fileId, [FromQuery] bool download = false)
        {
            var result = _sessionService.GetSharedFile(token, fileId);
            if (result.ResultType != ServiceResultType.Success)
                return ToActionResult(result);

            SetPrivateHeaders();
            var file = result.Data!;
            return download
                ? PhysicalFile(file.FullPath, file.ContentType, $"{fileId}{Path.GetExtension(file.FullPath)}", enableRangeProcessing: true)
                : PhysicalFile(file.FullPath, file.ContentType, enableRangeProcessing: true);
        }

        // Zip ca phien, nen ngay khi tai (khong luu ban zip tren dia).
        // NoCompression: anh/video da nen san, nen lai chi ton CPU.
        [AllowAnonymous]
        [EnableRateLimiting(ShareRateLimit.Session)]
        [HttpGet("share/{token}/zip")]
        public async Task<IActionResult> DownloadZip([FromRoute] string token)
        {
            var result = _sessionService.GetZip(token);
            if (result.ResultType != ServiceResultType.Success)
                return ToActionResult(result);

            var zip = result.Data!;
            SetPrivateHeaders();
            Response.ContentType = "application/zip";
            Response.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
            {
                FileNameStar = zip.FileName
            }.ToString();

            var ct = HttpContext.RequestAborted;
            var body = new AsyncOnlyWriteStream(Response.Body);
            await using (var archive = await ZipArchive.CreateAsync(body, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: null, ct))
            {
                foreach (var entry in zip.Entries)
                {
                    var zipEntry = archive.CreateEntry(entry.EntryName, CompressionLevel.NoCompression);
                    zipEntry.LastWriteTime = System.IO.File.GetLastWriteTime(entry.FullPath);
                    await using var input = new FileStream(entry.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read,
                        bufferSize: 81920, useAsync: true);
                    await using var output = await zipEntry.OpenAsync(ct);
                    await input.CopyToAsync(output, ct);
                }
            }
            await body.FlushAsync(ct);
            return new EmptyResult();
        }

        private void SetPrivateHeaders()
        {
            Response.Headers.CacheControl = "private, no-store";
            Response.Headers["X-Robots-Tag"] = "noindex, nofollow";
            Response.Headers["Referrer-Policy"] = "no-referrer";
        }
    }
}
