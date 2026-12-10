using Application.DTOs.Identites;
using Application.Interfaces.Commons;
using Domain.Entities;
using Shared.Results;

namespace Application.Interfaces;
public interface IVideoService : IGenericService<Video, VideoDto, CreateVideoDto, int>
{
    Task<ServiceResult<VideoDto>> UploadAsync(CreateVideoDto dto, Stream content);

    // Duong dan tuyet doi toi file video ung voi token chia se (khach xem/tai khong can dang nhap)
    ServiceResult<string> GetSharedVideoPath(string token);

    // Xoa toi da batchSize video tao truoc cutoff (file + ban ghi); giong IPhotoServices.DeleteExpiredAsync
    Task<(int Scanned, int Deleted)> DeleteExpiredAsync(DateTime cutoff, int batchSize, CancellationToken ct = default);
}