using System.Buffers.Text;
using System.Security.Cryptography;

namespace Application.Security;

// Token chia se cho khach tai anh/video khong can dang nhap (QR / link web).
// 12 byte ngau nhien = 96 bit => 16 ky tu base64url. Du an toan cho media song 6 thang + rate limit.
public static class ShareToken
{
    public const int Bytes = 12;
    public const int Length = 16;

    public static string Generate() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Bytes));

    // Loai token sai dinh dang truoc khi cham DB
    public static bool IsValidFormat(string? token) =>
        token is { Length: Length } && Base64Url.IsValid(token);
}
