using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Identites.Payment;

public class CreatePaymentNotifyDto
{
    [MaxLength(50)] public required string RequestId { get; set; }
    public required DateTime RequestTime { get; set; }
    public DateTime? BankTranTime { get; set; }
    [MaxLength(50)] public required string ReferenceId { get; set; }
    [MaxLength(50)] public required string MapId { get; set; }
    public required decimal Amount { get; set; }
    [MaxLength(200)] public required string Signature { get; set; }
    [MaxLength(50)] public required string MerchantCode { get; set; }
    public required decimal Fee { get; set; }
    [MaxLength(50)] public required string VaName { get; set; }
    [MaxLength(50)] public required string VaAcc { get; set; }
    [MaxLength(50)] public string? BankCode { get; set; }
    [MaxLength(50)] public string? BankName { get; set; }
    [MaxLength(500)] public string? Remark { get; set; }
}