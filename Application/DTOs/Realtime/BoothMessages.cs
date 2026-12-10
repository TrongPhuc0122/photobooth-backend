using Application.DTOs.Identites;
using Shared;

namespace Application.DTOs.Realtime;

// Tên phương thức phía booth lắng nghe (connection.On("<tên>", ...))
public static class BoothEvents
{
    public const string PaymentPaid = "PaymentPaid";
    public const string SettingChanged = "SettingChanged";
}

public class PaymentPaidMessage
{
    public int PaymentId { get; set; }
    public string MapId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public string ReferenceId { get; set; } = string.Empty;
    public DateTime PaidAt { get; set; }
}

public class SettingChangedMessage
{
    public SettingDto Setting { get; set; } = new();
    // true: áp dụng ngay; booth xác nhận lại bằng hub method ConfirmSetting(settingId) hoặc POST api/setting/booth-info
    public bool ApplyImmediately { get; set; } = true;
    public DateTime SentAt { get; set; }
}
