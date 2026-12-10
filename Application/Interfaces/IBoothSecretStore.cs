namespace Application.Interfaces;

public interface IBoothSecretStore
{
    // Sinh secret mới cho booth, lưu (đã mã hoá) và trả secret dạng base64 - CHỈ hiển thị 1 lần.
    // Secret cũ mất hiệu lực ngay.
    Task<string> RotateAsync(Guid boothId);

    // Secret của booth; null nếu booth không tồn tại / đã xoá / chưa cấp secret
    byte[]? GetSecret(Guid boothId);
}
