namespace Application.Security;

public class BoothSecurityOptions
{
    public const string Section = "BoothSecurity";

    // Khoá chủ (base64 của 32 byte) mã hoá secret của booth khi lưu DB.
    // KHÔNG ghi vào appsettings.json: đặt bằng user-secrets (dev) hoặc biến môi trường BoothSecurity__MasterKey (production).
    public string MasterKey { get; set; } = string.Empty;

    // Bắt buộc HTTPS/wss cho kênh booth
    public bool RequireHttps { get; set; } = true;

    // Độ lệch đồng hồ tối đa giữa booth và server khi kiểm tra token (giây)
    public int ClockSkewSeconds { get; set; } = 60;
}
