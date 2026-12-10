using Application.DTOs.Realtime;
using Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace API.Hubs;

// Tin gửi dạng JSON thường: kênh đã được mã hoá bằng TLS (wss) và chỉ booth đã xác thực mới vào được group của mình.
public class SignalRBoothNotifier : IBoothNotifier
{
    private readonly IHubContext<BoothHub> _hub;
    private readonly ILogger<SignalRBoothNotifier> _logger;

    public SignalRBoothNotifier(IHubContext<BoothHub> hub, ILogger<SignalRBoothNotifier> logger)
    {
        _hub = hub;
        _logger = logger;
    }

    public Task PaymentPaidAsync(Guid boothId, PaymentPaidMessage message)
        => SendAsync(boothId, BoothEvents.PaymentPaid, message);

    public Task SettingChangedAsync(Guid boothId, SettingChangedMessage message)
        => SendAsync(boothId, BoothEvents.SettingChanged, message);

    private async Task SendAsync(Guid boothId, string eventName, object payload)
    {
        try
        {
            await _hub.Clients.Group(BoothHub.GroupOf(boothId)).SendAsync(eventName, payload);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Gửi {Event} tới booth {BoothId} thất bại", eventName, boothId);
        }
    }
}
