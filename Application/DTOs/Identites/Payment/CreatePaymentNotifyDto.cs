using System.ComponentModel.DataAnnotations;

namespace Application.DTOs.Identites.Payment;

// Mục 6.6.2 tài liệu EPAY. Các trường bắt buộc để nullable (không dùng `required`) để thiếu trường
// vẫn đọc được JSON và service trả mã 124 kèm tên trường, thay vì framework trả 400.
public class CreatePaymentNotifyDto
{
    [MaxLength(50)] public string? RequestId { get; set; }
    public DateTime? RequestTime { get; set; }
    public DateTime? BankTranTime { get; set; }
    [MaxLength(50)] public string? ReferenceId { get; set; }
    [MaxLength(50)] public string? MapId { get; set; }
    public decimal? Amount { get; set; }
    public string? Signature { get; set; }
    [MaxLength(50)] public string? MerchantCode { get; set; }
    public decimal? Fee { get; set; }
    [MaxLength(50)] public string? VaName { get; set; }
    [MaxLength(50)] public string? VaAcc { get; set; }
    [MaxLength(50)] public string? BankCode { get; set; }
    [MaxLength(50)] public string? BankName { get; set; }
    [MaxLength(500)] public string? Remark { get; set; }
}
