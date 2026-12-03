using Shared;

namespace Application.DTOs.Identites.Payment;

public class PaymentFEDto
{
    public int PaymentId { get; set; }
    public string BoothName { get; set; } = string.Empty;
    public Guid BoothId { get; set; }
    public int BoothPaymentId { get; set; }
    public decimal amount { get; set; }
    public PaymentStatus Status { get; set; }
    public string? Message { get; set; }
    public DateTime RecieveAt { get; set; }
    public DateTime CreateAt { get; set; }
}