using System.Linq.Expressions;
using Application.DTOs;
using Application.DTOs.Commons;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Application.Services.Commons;
using AutoMapper;
using Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Shared.QueryParameter;
using Shared.Results;
using SixLabors.ImageSharp;


namespace Application.Services;
public class TopicService : GenericService<Topic, TopicDto, CreateTopicDto, int>, ITopicService
{
    private readonly IGenericRepository<Frame, int> _frameRepository;
    private readonly IConfiguration _configuration;
    public TopicService(
        IGenericRepository<Topic, int> repository,
        IGenericRepository<Frame, int> frameRepository,
        IMapper mapper,
        IUnitOfWork unitOfWork,
        IConfiguration configuration
    ) : base(repository,  mapper, unitOfWork)
    {
        _frameRepository = frameRepository;
        _configuration = configuration;    
    }

    private const int RequiredWidth = 1200;
    private const int RequiredHeight = 1800;

    public async override Task<ServiceResult<TopicDto>> CreateAsync(CreateTopicDto dto)
    {
        // 1. Kiểm tra dữ liệu đầu vào
        if (string.IsNullOrWhiteSpace(dto.TopicName))
            return ServiceResult<TopicDto>.ValidationError("Tên topic không được để trống");
        if (string.IsNullOrWhiteSpace(dto.Avatar))
            return ServiceResult<TopicDto>.ValidationError("Avatar không được để trống");

        // 2. Trùng tên (GetSingleByCondition ném KeyNotFoundException khi không thấy => hợp lệ)
        try
        {
            _repository.GetSingleByCondition(t => t.TopicName == dto.TopicName);
            return ServiceResult<TopicDto>.ValidationError($"Đã tồn tại topic: {dto.TopicName}");
        }
        catch (KeyNotFoundException)
        {
        }

        // 3. Frame phải tồn tại
        var frame = _frameRepository.GetMulti(f => dto.FrameIds.Contains(f.FrameId));
        if (frame.Count() != dto.FrameIds.Count())
            return ServiceResult<TopicDto>.NotFound($"Không tồn tại Frame với Id: {string.Join(", ", dto.FrameIds)}");

        // 4. Avatar phải là base64 hợp lệ VÀ là ảnh thật
        byte[] avatarBytes;
        try
        {
            avatarBytes = Convert.FromBase64String(CleanBase64(dto.Avatar));
        }
        catch (FormatException)
        {
            return ServiceResult<TopicDto>.ValidationError("Dữ liệu base64 không hợp lệ");
        }
        try
        {
            Image.Identify(avatarBytes);
        }
        catch (Exception)
        {
            return ServiceResult<TopicDto>.ValidationError("Avatar không phải ảnh hợp lệ");
        }

        // 5. Lưu: nằm ngoài mọi catch KeyNotFound nên lỗi DB/file luôn được bắt ở đây
        try
        {
            var topic = new Topic
            {
                TopicName = dto.TopicName,
                Avatar = string.Empty,
                Base64Avatar = dto.Avatar,
                layoutType = dto.layoutType,
                BranchCode = dto.BranchCode,
                CreateAt = DateTime.UtcNow
            };
            // Gắn frame: EF tự điền TopicId và lưu bảng liên kết trong cùng lần SaveChanges
            foreach (var frameId in dto.FrameIds)
                topic.TopicsFrames.Add(new TopicsFrames { FrameId = frameId });
            _repository.Add(topic);
            await _unitOfWork.SaveChangesAsync();

            var avatarUrl = await SaveImageAsync(topic.TopicId, "avatar", avatarBytes);
            topic.Avatar = avatarUrl;
            await _unitOfWork.SaveChangesAsync();

            var result = new TopicDto
            {
                TopicId = topic.TopicId,
                TopicName = topic.TopicName,
                layoutType = topic.layoutType,
                FrameCount = topic.TopicsFrames.Count,
                Avatar = topic.Avatar,
                BranchCode = topic.BranchCode,
                CreateAt = topic.CreateAt
            };

            return ServiceResult<TopicDto>.Created(result);
        }
        catch (Exception ex)
        {
            return ServiceResult<TopicDto>.InternalServerError($"Lỗi tạo topic: {ex.Message}");
        }
    }

    // PUT: không dùng base vì mapper CreateTopicDto -> Topic sẽ ghi đè Avatar (URL) bằng chuỗi base64.
    // Avatar rỗng = giữ ảnh cũ. Không đổi danh sách frame.
    public async override Task<ServiceResult<TopicDto>> UpdateAsync(int id, CreateTopicDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.TopicName))
            return ServiceResult<TopicDto>.ValidationError("Tên topic không được để trống");

        Topic topic;
        try
        {
            topic = _repository.GetSingleById(id);
        }
        catch (KeyNotFoundException)
        {
            return ServiceResult<TopicDto>.NotFound($"Không tìm thấy TopicId = {id}");
        }

        // Trùng tên với topic KHÁC (TopicId != id để không tự trùng với chính nó)
        try
        {
            _repository.GetSingleByCondition(t => t.TopicName == dto.TopicName && t.TopicId != id);
            return ServiceResult<TopicDto>.ValidationError($"Đã tồn tại topic: {dto.TopicName}");
        }
        catch (KeyNotFoundException)
        {
        }

        // Ảnh mới (nếu có) phải là base64 hợp lệ và là ảnh thật
        byte[]? avatarBytes = null;
        if (!string.IsNullOrWhiteSpace(dto.Avatar))
        {
            try
            {
                avatarBytes = Convert.FromBase64String(CleanBase64(dto.Avatar));
            }
            catch (FormatException)
            {
                return ServiceResult<TopicDto>.ValidationError("Dữ liệu base64 không hợp lệ");
            }
            try
            {
                Image.Identify(avatarBytes);
            }
            catch (Exception)
            {
                return ServiceResult<TopicDto>.ValidationError("Avatar không phải ảnh hợp lệ");
            }
        }

        try
        {
            topic.TopicName = dto.TopicName;
            topic.layoutType = dto.layoutType;
            topic.BranchCode = dto.BranchCode;
            if (avatarBytes != null)
                topic.Base64Avatar = dto.Avatar;

            _repository.Update(topic);
            await _unitOfWork.SaveChangesAsync();

            // Ghi file SAU khi lưu DB thành công; URL giữ nguyên nên ảnh cũ bị thay tại chỗ
            if (avatarBytes != null)
                await SaveImageAsync(topic.TopicId, "avatar", avatarBytes);

            return ServiceResult<TopicDto>.Success(_mapper.Map<TopicDto>(topic));
        }
        catch (Exception ex)
        {
            return ServiceResult<TopicDto>.InternalServerError($"Lỗi cập nhật topic: {ex.Message}");
        }
    }

    public ServiceResult<PagedResult<TopicDto>> GetAll(TopicQueryParameters parameters)
    {
        try
        {
            var genericParams = new GenericQueryParameters
            {
                Take = parameters.Take,
                Index = parameters.Index,
                PageSize = parameters.PageSize,
                SortBy = parameters.SortBy,
                SortDirection = parameters.SortDirection,
                Search = parameters.Search         
            };
            Expression<Func<Topic, bool>>? predicate = null;
            if (parameters.layoutType.HasValue && !string.IsNullOrEmpty(parameters.BranchCode))
                predicate = t => t.layoutType == parameters.layoutType.Value && t.BranchCode == parameters.BranchCode;
            else if (parameters.layoutType.HasValue)
                predicate = t => t.layoutType == parameters.layoutType.Value;
            else if (!string.IsNullOrEmpty(parameters.BranchCode))
                predicate = t => t.BranchCode == parameters.BranchCode;

            string[] searchProperties = { "TopicName", "BranchCode", "layoutType" };
            string[] includes = { "TopicsFrames.Frame" };
            var pagedEntities = _repository.GetPaged(predicate, genericParams, searchProperties, includes);

            var result = pagedEntities.Items.Select(t => new TopicDto
            {
                TopicId = t.TopicId,
                TopicName = t.TopicName,
                layoutType = t.layoutType,
                FrameCount = t.TopicsFrames.Count,
                Avatar = t.Avatar,
                Base64Avatar = t.Base64Avatar,
                BranchCode = t.BranchCode,
                CreateAt = t.CreateAt
            });

            var pagedResult = new PagedResult<TopicDto>(
                result,
                pagedEntities.TotalCount,
                pagedEntities.Index,
                pagedEntities.PageSize
            );
            return ServiceResult<PagedResult<TopicDto>>.Success(pagedResult);
        }
        catch (Exception ex)
        {
            return ServiceResult<PagedResult<TopicDto>>.InternalServerError($"Lỗi truy vấn: {ex.Message}");
        }
    }

    public ServiceResult<IEnumerable<TopicOptionDto>> GetAllOptions()
    {
        var topics = _repository.GetAll();
        var result = topics.Select(t => new TopicOptionDto
        {
            TopicName = t.TopicName,
            TopicId = t.TopicId,
        });
        return ServiceResult<IEnumerable<TopicOptionDto>>.Success(result);
    }
    
    public override ServiceResult<TopicDto> GetById(int id)
    {
        Topic topic;
        try
        {
            topic = _repository.GetSingleById(id);
            var result = _mapper.Map<TopicDto>(topic);
            return ServiceResult<TopicDto>.Success(result);
        }
        catch (KeyNotFoundException)
        {
            return ServiceResult<TopicDto>.NotFound($"Không tìm thấy TopicId = {id}");
        }
        catch(Exception ex)
        {
            return ServiceResult<TopicDto>.InternalServerError($"Lỗi truy vấn: {ex.Message}");
        }
    }

    private static string CleanBase64(string base64)
    {
        var commaIndex = base64.IndexOf(',');
        return commaIndex >= 0 ? base64[(commaIndex + 1)..] : base64;
    }

    private async Task<string> SaveImageAsync(int topicId, string imageType, byte[] imageBytes)
    {
        var storagePath = _configuration["TopicStorage:Path"]
            ?? throw new InvalidOperationException("Thiếu cấu hình TopicStorage:Path");
        var baseUrl = _configuration["TopicStorage:BaseUrl"]
            ?? throw new InvalidOperationException("Thiếu cấu hình TopicStorage:BaseUrl");

        var rootPath = Path.IsPathRooted(storagePath)
            ? storagePath
            : Path.Combine(Directory.GetCurrentDirectory(), storagePath);

        var folderPath = Path.Combine(rootPath, topicId.ToString());

        if (!Directory.Exists(folderPath))
        {
            Directory.CreateDirectory(folderPath);
        }

        var fileName = $"{imageType}.png";
        var filePath = Path.Combine(folderPath, fileName);

        await File.WriteAllBytesAsync(filePath, imageBytes);

        return $"{baseUrl}/Topic/{topicId}/{fileName}";
    }
}