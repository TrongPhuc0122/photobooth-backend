using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Identites.Payment;

public class PaymentNotifyDto
{
    [MaxLength(4)] public required string ResponseCode { get; set; }
    [MaxLength(200)] public required string ResponseMessage { get; set; }
}