using Application.DTOs.Notification;
using Application.Interfaces.Services.Notification;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Notifications
{
    public class NoOpNotificationService : INotificationService
    {
        private readonly ILogger<NoOpNotificationService> _logger;
        public NoOpNotificationService(ILogger<NoOpNotificationService> logger) => _logger = logger;

        public Task SendAsync(NotificationMessage message)
        {
            _logger.LogWarning("Chưa cấu hình gửi thông báo, bỏ qua tin: {Title}", message.Title);
            return Task.CompletedTask;
        }
    }
}