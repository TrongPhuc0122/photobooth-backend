namespace Application.DTOs.Identites;

public class PushSettingDto
{
    // Danh sách booth nhận cấu hình. Để trống => mọi booth đang dùng setting này.
    // Booth được chỉ định sẽ được gán SettingId = setting này.
    public List<Guid>? BoothIds { get; set; }
}

public class PushSettingResultDto
{
    public int SettingId { get; set; }
    public List<Guid> BoothIds { get; set; } = new();
}
