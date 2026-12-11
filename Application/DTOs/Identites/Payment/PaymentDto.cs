using Shared;

namespace Application.DTOs.Identites.Payment;

public class PaymentDto
{
    // Booth gửi lại PaymentId khi tạo hóa đơn (CreateInvoicesDto.PaymentId)
    public int PaymentId { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; }
    public required string QR { get; set; }
    public string? Message { get; set; }
    
}