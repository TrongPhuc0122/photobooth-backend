using API.Security;
using Application.DTOs.Identites;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs;

// Booth kết nối: https://<host>/hubs/booth (wss), token HMAC ở header Authorization: Bearer <token>
// Đặc tả đầy đủ: docs/booth-realtime-security.md
// Server -> booth: "PaymentPaid", "SettingChanged" (Application/DTOs/Realtime/BoothMessages.cs)
// Booth -> server: ConfirmSetting(settingId)
[Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
public class BoothHub : Hub
{
    public const string Path = "/hubs/booth";
    public static string GroupOf(Guid boothId) => $"booth:{boothId:D}";

    private readonly ISettingService _settingService;
    private readonly ILogger<BoothHub> _logger;

    public BoothHub(ISettingService settingService, ILogger<BoothHub> logger)
    {
        _settingService = settingService;
        _logger = logger;
    }

    private Guid BoothId => Guid.Parse(Context.User!.FindFirst(BoothAuthDefaults.BoothIdClaim)!.Value);

    public override async Task OnConnectedAsync()
    {
        // Một booth có thể có nhiều kết nối (mở lại app, mạng chập chờn) => dùng group thay vì map 1-1
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupOf(BoothId));
        _logger.LogInformation("Booth {BoothId} kết nối hub ({ConnectionId})", BoothId, Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Booth {BoothId} ngắt kết nối hub ({ConnectionId})", BoothId, Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    // Booth báo đã áp dụng xong cấu hình (tương đương POST api/setting/booth-info)
    public async Task<bool> ConfirmSetting(int settingId)
    {
        var result = await _settingService.BoothInfor(new CreateSettingLogDto { BoothId = BoothId, SettingId = settingId });
        return result.IsSuccess;
    }
}
