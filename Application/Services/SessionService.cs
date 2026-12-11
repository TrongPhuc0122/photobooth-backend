using Application.DTOs.Identites;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Application.Security;
using Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using QRCoder;
using Shared.Results;

namespace Application.Services;

public class SessionService : ISessionService
{
    // Chi nhan anh / clip, theo duoi file booth gui len
    private static readonly Dictionary<string, string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".mp4"] = "video/mp4",
        [".mov"] = "video/quicktime",
    };
    private const int MaxFilesPerSession = 200;

    private readonly IGenericRepository<CaptureSession, int> _repository;
    private readonly IGenericRepository<SessionFile, int> _fileRepository;
    private readonly IGenericRepository<Invoice, int> _invoiceRepository;
    private readonly IGenericRepository<Photo, int> _photoRepository;
    private readonly IGenericRepository<Video, int> _videoRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly string _sessionRoot;
    private readonly string _imagePath;
    private readonly string _videoRoot;
    private readonly string _shareBaseUrl;

    public SessionService(
        IGenericRepository<CaptureSession, int> repository,
        IGenericRepository<SessionFile, int> fileRepository,
        IGenericRepository<Invoice, int> invoiceRepository,
        IGenericRepository<Photo, int> photoRepository,
        IGenericRepository<Video, int> videoRepository,
        IConfiguration configuration,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _fileRepository = fileRepository;
        _invoiceRepository = invoiceRepository;
        _photoRepository = photoRepository;
        _videoRepository = videoRepository;
        _unitOfWork = unitOfWork;

        _sessionRoot = Path.GetFullPath(configuration["SessionStorage:Path"]
            ?? throw new InvalidOperationException("Thiếu cấu hình SessionStorage:Path"), AppContext.BaseDirectory);
        // Giu dung cach PhotoService / VideoService phan giai duong dan
        _imagePath = configuration["ImageStorage:Path"]!;
        _videoRoot = Path.GetFullPath(configuration["VideoStorage:Path"]!, AppContext.BaseDirectory);
        _shareBaseUrl = (configuration["PhotoShare:BaseUrl"]
            ?? throw new InvalidOperationException("Thiếu cấu hình PhotoShare:BaseUrl")).TrimEnd('/');
    }

    public async Task<ServiceResult<CaptureSession>> GetOrCreateAsync(Guid boothId, string invoiceCode)
    {
        if (string.IsNullOrWhiteSpace(invoiceCode))
            return ServiceResult<CaptureSession>.ValidationError("Thiếu mã hóa đơn");

        var existing = FindByInvoice(invoiceCode);
        if (existing != null)
        {
            return existing.BoothId == boothId
                ? ServiceResult<CaptureSession>.Success(existing)
                : ServiceResult<CaptureSession>.ValidationError("Hóa đơn không thuộc booth này");
        }

        var invoice = _invoiceRepository.Query().FirstOrDefault(i => i.InvoiceCode == invoiceCode);
        if (invoice == null)
            return ServiceResult<CaptureSession>.ValidationError("Không tồn tại hóa đơn");
        if (invoice.BoothId != boothId)
            return ServiceResult<CaptureSession>.ValidationError("Hóa đơn không thuộc booth này");

        var session = new CaptureSession
        {
            BoothId = boothId,
            InvoiceCode = invoiceCode,
            AccessToken = ShareToken.Generate(),
            CreatedAt = DateTime.UtcNow
        };
        _repository.Add(session);
        try
        {
            await _unitOfWork.SaveChangesAsync();
            return ServiceResult<CaptureSession>.Created(session);
        }
        catch (Exception)
        {
            // Anh va video cua cung phien upload song song => ca 2 cung tao, 1 ben vuong unique InvoiceCode
            _repository.Detach(session);
            existing = FindByInvoice(invoiceCode);
            if (existing != null && existing.BoothId == boothId)
                return ServiceResult<CaptureSession>.Success(existing);
            throw;
        }
    }

    public SessionLinkDto BuildLink(CaptureSession session)
    {
        var url = $"{_shareBaseUrl}/session?Search={session.AccessToken}";
        var qrData = new QRCodeGenerator().CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        return new SessionLinkDto
        {
            URL = url,
            QRCode = Convert.ToBase64String(new PngByteQRCode(qrData).GetGraphic(10))
        };
    }

    public async Task<ServiceResult<SessionLinkDto>> AddFilesAsync(Guid boothId, string invoiceCode, IReadOnlyList<IFormFile> files)
    {
        if (files.Count == 0)
            return ServiceResult<SessionLinkDto>.ValidationError("Thiếu file");
        foreach (var f in files)
        {
            if (f.Length == 0)
                return ServiceResult<SessionLinkDto>.ValidationError($"File rỗng: {f.FileName}");
            if (!AllowedTypes.ContainsKey(Path.GetExtension(f.FileName)))
                return ServiceResult<SessionLinkDto>.ValidationError(
                    $"Không hỗ trợ file {f.FileName} (chỉ nhận {string.Join(", ", AllowedTypes.Keys)})");
        }

        var sessionResult = await GetOrCreateAsync(boothId, invoiceCode);
        if (sessionResult.Data == null)
            return ServiceResult<SessionLinkDto>.ValidationError(sessionResult.Message ?? "Không tạo được phiên");
        var session = sessionResult.Data;

        var currentOrders = _fileRepository.Query()
            .Where(f => f.SessionId == session.SessionId)
            .Select(f => f.Order)
            .ToList();
        if (currentOrders.Count + files.Count > MaxFilesPerSession)
            return ServiceResult<SessionLinkDto>.ValidationError($"Mỗi phiên tối đa {MaxFilesPerSession} file");
        var nextOrder = currentOrders.Count == 0 ? 1 : currentOrders.Max() + 1;

        Directory.CreateDirectory(_sessionRoot);
        var written = new List<string>();
        try
        {
            foreach (var f in files)
            {
                var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                var storedName = $"{Guid.NewGuid():N}{ext}";
                var fullPath = Path.Combine(_sessionRoot, storedName);
                await using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    written.Add(fullPath);
                    await f.CopyToAsync(fs);
                }

                _fileRepository.Add(new SessionFile
                {
                    SessionId = session.SessionId,
                    StoredName = storedName,
                    Order = nextOrder++,
                    ContentType = AllowedTypes[ext],
                    Size = f.Length,
                    CreatedAt = DateTime.UtcNow
                });
            }
            await _unitOfWork.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            foreach (var path in written)
                if (File.Exists(path)) File.Delete(path);
            return ServiceResult<SessionLinkDto>.InternalServerError($"Lỗi lưu file phiên chụp: {ex.Message}");
        }

        return ServiceResult<SessionLinkDto>.Created(BuildLink(session));
    }

    public ServiceResult<SessionShareDto> GetShare(string token)
    {
        var session = FindByToken(token);
        if (session == null)
            return ServiceResult<SessionShareDto>.NotFound("Không tìm thấy phiên chụp");

        var photos = _photoRepository.Query()
            .Where(p => p.InvoiceCode == session.InvoiceCode && p.AccessToken != null)
            .OrderBy(p => p.PhotoId)
            .Select(p => p.AccessToken!)
            .ToList();
        var videoToken = _videoRepository.Query()
            .Where(v => v.InvoiceCode == session.InvoiceCode && v.AccessToken != null)
            .Select(v => v.AccessToken)
            .FirstOrDefault();
        var files = _fileRepository.Query()
            .Where(f => f.SessionId == session.SessionId)
            .OrderBy(f => f.Order)
            .Select(f => new { f.SessionFileId, f.ContentType, f.Size })
            .ToList();

        return ServiceResult<SessionShareDto>.Success(new SessionShareDto
        {
            CreatedAt = session.CreatedAt,
            Photos = photos.Select(t => $"api/Photo/share/{t}").ToList(),
            Video = videoToken == null ? null : $"api/Video/share/{videoToken}",
            Files = files.Select(f => new SessionFileDto
            {
                Id = f.SessionFileId,
                ContentType = f.ContentType,
                Size = f.Size,
                Url = $"api/Session/share/{token}/files/{f.SessionFileId}"
            }).ToList(),
            Zip = $"api/Session/share/{token}/zip"
        });
    }

    public ServiceResult<SharedFileDto> GetSharedFile(string token, int fileId)
    {
        var session = FindByToken(token);
        if (session == null)
            return ServiceResult<SharedFileDto>.NotFound("Không tìm thấy file");

        // Loc theo SessionId: fileId tang dan nhung chi mo duoc file cua dung phien
        var file = _fileRepository.Query()
            .FirstOrDefault(f => f.SessionFileId == fileId && f.SessionId == session.SessionId);
        var fullPath = file == null ? null : SessionFilePath(file.StoredName);
        if (fullPath == null || !File.Exists(fullPath))
            return ServiceResult<SharedFileDto>.NotFound("Không tìm thấy file");

        return ServiceResult<SharedFileDto>.Success(new SharedFileDto(fullPath, file!.ContentType));
    }

    public ServiceResult<SessionZipDto> GetZip(string token)
    {
        var session = FindByToken(token);
        if (session == null)
            return ServiceResult<SessionZipDto>.NotFound("Không tìm thấy phiên chụp");

        var entries = new List<SessionZipEntry>();

        // Anh cuoi
        var photoFiles = _photoRepository.Query()
            .Where(p => p.InvoiceCode == session.InvoiceCode)
            .OrderBy(p => p.PhotoId)
            .Select(p => p.ImageUrl)
            .ToList();
        for (var i = 0; i < photoFiles.Count; i++)
        {
            var name = Path.GetFileName(photoFiles[i]);
            if (string.IsNullOrEmpty(name)) continue;
            var path = Path.GetFullPath(Path.Combine(_imagePath, name));
            var entryName = photoFiles.Count == 1 ? "anh-in.png" : $"anh-in-{i + 1}.png";
            if (File.Exists(path)) entries.Add(new SessionZipEntry(entryName, path));
        }

        // Video
        var videoFile = _videoRepository.Query()
            .Where(v => v.InvoiceCode == session.InvoiceCode)
            .Select(v => v.VideoPath)
            .FirstOrDefault();
        var videoName = Path.GetFileName(videoFile);
        if (!string.IsNullOrEmpty(videoName))
        {
            var path = Path.Combine(_videoRoot, videoName);
            if (File.Exists(path)) entries.Add(new SessionZipEntry("video.mp4", path));
        }

        // Anh / clip goc
        var files = _fileRepository.Query()
            .Where(f => f.SessionId == session.SessionId)
            .OrderBy(f => f.Order)
            .Select(f => new { f.Order, f.StoredName })
            .ToList();
        foreach (var f in files)
        {
            var path = SessionFilePath(f.StoredName);
            if (path != null && File.Exists(path))
                entries.Add(new SessionZipEntry($"anh-goc/{f.Order:D3}{Path.GetExtension(f.StoredName)}", path));
        }

        if (entries.Count == 0)
            return ServiceResult<SessionZipDto>.NotFound("Phiên chụp chưa có file");

        return ServiceResult<SessionZipDto>.Success(new SessionZipDto
        {
            FileName = $"photobooth-{session.CreatedAt:yyyyMMdd-HHmm}.zip",
            Entries = entries
        });
    }

    public async Task<(int Scanned, int Deleted)> DeleteExpiredAsync(DateTime cutoff, int batchSize, CancellationToken ct = default)
    {
        var expired = _repository.Query()
            .Where(s => s.CreatedAt < cutoff)
            .OrderBy(s => s.SessionId)
            .Take(batchSize)
            .ToList();
        if (expired.Count == 0) return (0, 0);

        var ids = expired.Select(s => s.SessionId).ToList();
        var filesBySession = _fileRepository.Query()
            .Where(f => ids.Contains(f.SessionId))
            .Select(f => new { f.SessionId, f.StoredName })
            .ToList()
            .ToLookup(f => f.SessionId, f => f.StoredName);

        var deleted = 0;
        foreach (var session in expired)
        {
            ct.ThrowIfCancellationRequested();
            var allFilesGone = true;
            foreach (var storedName in filesBySession[session.SessionId])
            {
                var path = SessionFilePath(storedName);
                if (path == null) continue;
                try
                {
                    File.Delete(path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    allFilesGone = false;
                }
            }
            // Con file xoa loi thi giu phien (va ban ghi file) de lan sau xoa lai
            if (!allFilesGone) continue;

            // SessionFile xoa theo cascade
            _repository.Delete(session);
            deleted++;
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return (expired.Count, deleted);
    }

    private CaptureSession? FindByInvoice(string invoiceCode) =>
        _repository.Query().FirstOrDefault(s => s.InvoiceCode == invoiceCode);

    private CaptureSession? FindByToken(string token) =>
        ShareToken.IsValidFormat(token)
            ? _repository.Query().FirstOrDefault(s => s.AccessToken == token)
            : null;

    // Chi lay ten file, khong cho thoat khoi thu muc phien
    private string? SessionFilePath(string storedName)
    {
        var name = Path.GetFileName(storedName);
        return string.IsNullOrEmpty(name) ? null : Path.Combine(_sessionRoot, name);
    }
}
