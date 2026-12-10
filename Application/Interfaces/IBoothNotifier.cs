using Application.DTOs.Realtime;

namespace Application.Interfaces;

// Đẩy sự kiện realtime xuống booth. Cài đặt bằng SignalR ở tầng API (API/Hubs).
// Lỗi gửi KHÔNG được làm hỏng nghiệp vụ gọi nó: cài đặt tự nuốt và log lỗi.
public interface IBoothNotifier
{
    Task PaymentPaidAsync(Guid boothId, PaymentPaidMessage message);
    Task SettingChangedAsync(Guid boothId, SettingChangedMessage message);
}
