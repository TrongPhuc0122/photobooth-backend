using Application.Interfaces.Commons;
using Domain.Entities;
using Shared.Results;
using Application.DTOs.Identites;

namespace Application.Interfaces;
public interface IPhotoServices : IGenericService<Photo, PhotoDto, CreatePhotoDto, int>
{
    Task<ServiceResult<PhotoDto>> CreatePhoto(CreatePhotoDto dto);
    Task<ServiceResult<PhotoDto>> GetPhoto(int id);

    // Duong dan tuyet doi toi file anh ung voi token chia se (khach tai anh khong can dang nhap)
    ServiceResult<string> GetSharedPhotoPath(string token);

    // Xoa toi da batchSize anh tao truoc cutoff (file + ban ghi).
    // Scanned: so ban ghi da xet, Deleted: so ban ghi da xoa (anh xoa file loi thi giu lai, lan sau thu tiep).
    Task<(int Scanned, int Deleted)> DeleteExpiredAsync(DateTime cutoff, int batchSize, CancellationToken ct = default);
}