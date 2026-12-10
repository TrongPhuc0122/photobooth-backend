namespace Application.DTOs.Identites.Payment;

public class EpayOptions
{
    public string BaseUrl { get; set; } = string.Empty;
    public string MerchantCode { get; set; } = string.Empty;
    public string Key3Des { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string PublicKey { get; set; } = string.Empty;
    public string PartnerCode { get; set; } = string.Empty;
    // pcode của lệnh huỷ VA theo tài liệu EPAY. Để trống => không gửi lệnh huỷ (tránh gửi nhầm pcode 9000 = đăng ký)
    public string CancelPcode { get; set; } = string.Empty;
}