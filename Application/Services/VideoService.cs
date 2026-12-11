using Application.DTOs.Identites;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Application.Security;
using Application.Services.Commons;
using AutoMapper;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using Shared.Results;

namespace Application.Services;

public class VideoService : GenericService<Video, VideoDto, CreateVideoDto, int>, IVideoService
{
    private readonly IGenericRepository<Invoice, int> _invoiceRepository;
    private readonly string _videoRoot;
    private readonly ISessionService _sessionService;

    public VideoService(
        IGenericRepository<Video, int> repository,
        IGenericRepository<Invoice, int> invoiceRepository,
        ISessionService sessionService,
        IConfiguration configuration,
        IMapper mapper,
        IUnitOfWork unitOfWork
    ) : base(repository, mapper, unitOfWork)
    {
        _invoiceRepository = invoiceRepository;
        _sessionService = sessionService;

        var path = configuration["VideoStorage:Path"]
            ?? throw new InvalidOperationException("Thiếu cấu hình VideoStorage:Path");
        _videoRoot = Path.GetFullPath(path, AppContext.BaseDirectory);
    }

    public async Task<ServiceResult<VideoDto>> UploadAsync(CreateVideoDto dto, Stream content)
    {
        Invoice? invoice;
        try
        {
            invoice = _invoiceRepository.Query().FirstOrDefault(i => i.InvoiceCode == dto.InvoiceCode);
            if (invoice == null)
            {
                return ServiceResult<VideoDto>.ValidationError("Không tồn tại hóa đơn");
            }
            if (invoice.BoothId != dto.BoothId)
            {
                return ServiceResult<VideoDto>.ValidationError("Hóa đơn không thuộc booth này");
            }
            if (_repository.CheckContains(v => v.InvoiceCode == dto.InvoiceCode))
            {
                return ServiceResult<VideoDto>.ValidationError("Đã tồn tại video cho hóa đơn này");
            }
        }
        catch (Exception ex)
        {
            return ServiceResult<VideoDto>.InternalServerError($"Lỗi tạo video 000: {ex.Message}");
        }

        // Video thuoc phien chup cua hoa don (hoa don da kiem tra o tren)
        var sessionResult = await _sessionService.GetOrCreateAsync(dto.BoothId, dto.InvoiceCode);
        if (sessionResult.Data == null)
            return ServiceResult<VideoDto>.ValidationError(sessionResult.Message ?? "Không tạo được phiên chụp");
        var session = sessionResult.Data;

        // Ten file ngau nhien thay vi {BoothId}_{InvoiceCode}: khong doan duoc tu ma hoa don
        var fileName = $"{Guid.NewGuid():N}.mp4";
        var finalPath = Path.Combine(_videoRoot, fileName);
        var tempPath = finalPath + ".tmp";

        try
        {
            Directory.CreateDirectory(_videoRoot);
            await using (var fs = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await content.CopyToAsync(fs);
            }
            File.Move(tempPath, finalPath);
        }
        catch (Exception ex)
        {
            if (File.Exists(tempPath)) File.Delete(tempPath);
            return ServiceResult<VideoDto>.InternalServerError($"Lỗi tạo video 001: {ex.Message}");
        }

        try
        {
            var video = new Video
            {
                BoothId = dto.BoothId,
                InvoiceCode = dto.InvoiceCode,
                VideoPath = fileName,
                AccessToken = ShareToken.Generate(),
                CreatedAt = DateTime.UtcNow
            };
            _repository.Add(video);
            await _unitOfWork.SaveChangesAsync();

            // 1 QR cho ca phien; token rieng cua video dung cho link video trong trang /session
            var link = _sessionService.BuildLink(session);
            var result = new VideoDto
            {
                BoothId = video.BoothId,
                InvoiceCode = video.InvoiceCode,
                VideoPath = video.VideoPath,
                CreatedAt = video.CreatedAt,
                URL = link.URL,
                QRCode = link.QRCode
            };
            return ServiceResult<VideoDto>.Created(result);
        }
        catch (Exception ex)
        {
            if (File.Exists(finalPath)) File.Delete(finalPath);
            return ServiceResult<VideoDto>.InternalServerError($"Lỗi tạo video 002: {ex.Message}");
        }
    }

    public ServiceResult<string> GetSharedVideoPath(string token)
    {
        if (!ShareToken.IsValidFormat(token))
            return ServiceResult<string>.NotFound("Không tìm thấy video");

        var videoPath = _repository.Query()
            .Where(v => v.AccessToken == token)
            .Select(v => v.VideoPath)
            .FirstOrDefault();
        var fileName = Path.GetFileName(videoPath);
        if (string.IsNullOrEmpty(fileName))
            return ServiceResult<string>.NotFound("Không tìm thấy video");

        var fullPath = Path.Combine(_videoRoot, fileName);
        if (!File.Exists(fullPath))
            return ServiceResult<string>.NotFound("Không tìm thấy video");

        return ServiceResult<string>.Success(fullPath);
    }

    public async Task<(int Scanned, int Deleted)> DeleteExpiredAsync(DateTime cutoff, int batchSize, CancellationToken ct = default)
    {
        var expired = _repository.Query()
            .Where(v => v.CreatedAt < cutoff)
            .OrderBy(v => v.VideoId)
            .Take(batchSize)
            .ToList();
        if (expired.Count == 0) return (0, 0);

        var deleted = 0;
        foreach (var video in expired)
        {
            ct.ThrowIfCancellationRequested();
            var fileName = Path.GetFileName(video.VideoPath);
            if (!string.IsNullOrEmpty(fileName))
            {
                try
                {
                    File.Delete(Path.Combine(_videoRoot, fileName));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // File dang bi khoa (vd khach dang xem) / khong co quyen: lan sau xoa lai
                    continue;
                }
            }
            _repository.Delete(video);
            deleted++;
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return (expired.Count, deleted);
    }
}
