using Application.Interfaces;
using Application.DTOs.Identites;
using Application.Interfaces.Commons;
using Application.Services.Commons;
using AutoMapper;
using Domain.Entities;
using Microsoft.Extensions.Configuration;
using Shared.Results;
using Application.Security;

namespace Application.Services;
public class PhotoService : GenericService<Photo, PhotoDto, CreatePhotoDto, int>, IPhotoServices 
{
    private readonly ISessionService _sessionService;
    private readonly string _imagePath;
    public PhotoService(
        ISessionService sessionService,
        IGenericRepository<Photo, int> repository,
        IConfiguration configuration,
        IMapper mapper,
        IUnitOfWork unitOfWork
    ) : base(repository, mapper, unitOfWork)
    {
        _sessionService = sessionService;
        _imagePath = configuration["ImageStorage:Path"]!;
    }
    public async Task<ServiceResult<PhotoDto>> CreatePhoto(CreatePhotoDto dto)
    {
        try
        {
            byte[] imageBytes = Convert.FromBase64String(dto.Base64Image);

            // Anh cuoi thuoc phien chup cua hoa don (kiem tra hoa don ton tai + thuoc booth)
            var sessionResult = await _sessionService.GetOrCreateAsync(dto.BoothId, dto.InvoiceCode);
            if (sessionResult.Data == null)
                return ServiceResult<PhotoDto>.ValidationError(sessionResult.Message ?? "Không tạo được phiên chụp");
            var session = sessionResult.Data;

            var photo = new Photo
            {
                BoothId = dto.BoothId,
                InvoiceCode = session.InvoiceCode,
                ImageUrl = string.Empty,
                PrintCount = 0,
                AccessToken = ShareToken.Generate(),
                CreatedAt = DateTime.UtcNow
            };
            _repository.Add(photo);
            await _unitOfWork.SaveChangesAsync();

            // Ten file ngau nhien (128-bit) thay vi PhotoId tang dan: tranh doan URL anh cua khach khac
            var fileName = $"{Guid.NewGuid():N}.png";
            var filePath = Path.Combine(_imagePath, fileName);
            await File.WriteAllBytesAsync(filePath, imageBytes);
            photo.ImageUrl = $"images/{fileName}";
            _repository.Update(photo);
            await _unitOfWork.SaveChangesAsync();

            // 1 QR cho ca phien: trang /session hien anh cuoi, video va nut tai zip.
            // Token rieng cua anh (photo.AccessToken) dung cho link anh trong trang do.
            var link = _sessionService.BuildLink(session);
            photo.QRCode = link.QRCode;
            await _unitOfWork.SaveChangesAsync();
            return ServiceResult<PhotoDto>.Created(new PhotoDto
            {
                QRCode = link.QRCode,
                URL = link.URL
            }); 
        }
        catch (FormatException)
        {
            return ServiceResult<PhotoDto>.ValidationError("Base64Image không hợp lệ");
        }
        catch(Exception ex)
        {
            return ServiceResult<PhotoDto>.InternalServerError($"Lỗi lưu ảnh {ex.Message}");
        }
        
    }
    public async Task<ServiceResult<PhotoDto>> GetPhoto(int id)
    {
        var photo = new Photo();
        try
        {
            photo = _repository.GetSingleById(id);
            // Anh cu (truoc khi co token chia se) chua co AccessToken: cap luon de admin xem duoc
            if (string.IsNullOrEmpty(photo.AccessToken))
            {
                photo.AccessToken = ShareToken.Generate();
                await _unitOfWork.SaveChangesAsync();
            }
            var dto = new PhotoDto
            {
                // Khong con static route /images: anh chi tai qua link chia se (rate limit, no-store)
                URL = $"api/Photo/share/{photo.AccessToken}",
                QRCode = photo.QRCode
            };
            return ServiceResult<PhotoDto>.Success(dto);
        }
        catch (KeyNotFoundException)
        {
            return ServiceResult<PhotoDto>.NotFound($"Không tìm thấy ảnh có id = {id}");
        }
    }

    public ServiceResult<string> GetSharedPhotoPath(string token)
    {
        // Loai token sai dinh dang truoc khi cham DB
        if (!ShareToken.IsValidFormat(token))
            return ServiceResult<string>.NotFound("Không tìm thấy ảnh");

        var imageUrl = _repository.Query()
            .Where(p => p.AccessToken == token)
            .Select(p => p.ImageUrl)
            .FirstOrDefault();
        var fileName = Path.GetFileName(imageUrl);
        if (string.IsNullOrEmpty(fileName))
            return ServiceResult<string>.NotFound("Không tìm thấy ảnh");

        var fullPath = Path.GetFullPath(Path.Combine(_imagePath, fileName));
        if (!File.Exists(fullPath))
            return ServiceResult<string>.NotFound("Không tìm thấy ảnh");

        return ServiceResult<string>.Success(fullPath);
    }

    public async Task<(int Scanned, int Deleted)> DeleteExpiredAsync(DateTime cutoff, int batchSize, CancellationToken ct = default)
    {
        var expired = _repository.Query()
            .Where(p => p.CreatedAt < cutoff)
            .OrderBy(p => p.PhotoId)
            .Take(batchSize)
            .ToList();
        if (expired.Count == 0) return (0, 0);

        var deleted = 0;
        foreach (var photo in expired)
        {
            ct.ThrowIfCancellationRequested();
            // ImageUrl dang "images/{file}": chi lay ten file, khong cho thoat khoi thu muc anh
            var fileName = Path.GetFileName(photo.ImageUrl);
            if (!string.IsNullOrEmpty(fileName))
            {
                try
                {
                    // File.Delete khong loi neu file khong ton tai (da bi xoa tay / lan truoc xoa file xong nhung chua xoa ban ghi)
                    File.Delete(Path.Combine(_imagePath, fileName));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // File dang bi khoa / khong co quyen: giu ban ghi de lan sau xoa lai
                    continue;
                }
            }
            _repository.Delete(photo);
            deleted++;
        }
        await _unitOfWork.SaveChangesAsync(ct);
        return (expired.Count, deleted);
    }
}
