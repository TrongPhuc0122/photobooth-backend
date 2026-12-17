using System.Text.Json.Serialization;

namespace Application.DTOs.Identites.Payment;

public class CreatePaymentDto
{
    // Strict: chỉ nhận số JSON (50000), không nhận chuỗi số ("50000") dù cấu hình mặc định của ASP.NET cho phép
    [JsonNumberHandling(JsonNumberHandling.Strict)]
    public required decimal Amount { get; set; }
}