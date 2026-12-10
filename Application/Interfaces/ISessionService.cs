using Application.DTOs.Identites;
using Domain.Entities;
using Microsoft.AspNetCore.Http;
using Shared.Results;

namespace Application.Interfaces;

public interface ISessionService
{
    // Lay phien theo hoa don, chua co thi tao. Kiem tra hoa don ton tai va thuoc booth.
    Task<ServiceResult<CaptureSession>> GetOrCreateAsync(Guid boothId, string invoiceCode);

    // Link web + QR cua phien: {PhotoShare:BaseUrl}/session?Search={token}
    SessionLinkDto BuildLink(CaptureSession session);

    // Booth upload anh / clip goc cua phien (goi nhieu lan duoc, file moi noi tiep thu tu)
    Task<ServiceResult<SessionLinkDto>> AddFilesAsync(Guid boothId, string invoiceCode, IReadOnlyList<IFormFile> files);

    // Phia khach (khong dang nhap)
    ServiceResult<SessionShareDto> GetShare(string token);
    ServiceResult<SharedFileDto> GetSharedFile(string token, int fileId);
    ServiceResult<SessionZipDto> GetZip(string token);

    // Xoa toi da batchSize phien tao truoc cutoff (file goc + ban ghi). Anh cuoi / video do worker xoa rieng.
    Task<(int Scanned, int Deleted)> DeleteExpiredAsync(DateTime cutoff, int batchSize, CancellationToken ct = default);
}
