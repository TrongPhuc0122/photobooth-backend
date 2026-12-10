using System.Security.Cryptography;
using System.Text;

namespace Application.Security;

// Xác thực booth khi kết nối kênh realtime (đặc tả: docs/booth-realtime-security.md).
// Mỗi booth có 1 secret 32 byte. Token mỗi lần kết nối:
//   token = "{boothId}.{unixSeconds}.{nonceHex}.{base64url(HMAC-SHA256(secret, "{boothId}|{unixSeconds}|{nonceHex}"))}"
// Việc mã hoá đường truyền do TLS (wss) đảm nhận.
public static class BoothCrypto
{
    public const int SecretSize = 32;
    public const int NonceSize = 16;

    public static byte[] GenerateSecret() => RandomNumberGenerator.GetBytes(SecretSize);

    public static byte[] Sign(byte[] secret, Guid boothId, long unixSeconds, string nonceHex)
        => HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes($"{boothId:D}|{unixSeconds}|{nonceHex}"));

    // Booth dùng hàm này để tạo token MỚI cho mỗi lần kết nối
    public static string CreateAuthToken(byte[] secret, Guid boothId, DateTimeOffset now)
    {
        var ts = now.ToUnixTimeSeconds();
        var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(NonceSize));
        var sig = Base64UrlEncode(Sign(secret, boothId, ts, nonce));
        return $"{boothId:D}.{ts}.{nonce}.{sig}";
    }

    public static bool TryParseAuthToken(string token, out Guid boothId, out long unixSeconds, out string nonceHex, out byte[] signature)
    {
        boothId = default; unixSeconds = default; nonceHex = string.Empty; signature = Array.Empty<byte>();
        var parts = token.Split('.');
        if (parts.Length != 4) return false;
        if (!Guid.TryParse(parts[0], out boothId)) return false;
        if (!long.TryParse(parts[1], out unixSeconds)) return false;
        if (parts[2].Length != NonceSize * 2 || !parts[2].All(Uri.IsHexDigit)) return false;
        nonceHex = parts[2].ToLowerInvariant();
        try { signature = Base64UrlDecode(parts[3]); } catch (FormatException) { return false; }
        return signature.Length == 32;
    }

    public static bool VerifySignature(byte[] secret, Guid boothId, long unixSeconds, string nonceHex, byte[] signature)
        => CryptographicOperations.FixedTimeEquals(Sign(secret, boothId, unixSeconds, nonceHex), signature);

    public static string Base64UrlEncode(byte[] data)
        => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] Base64UrlDecode(string s)
    {
        var b = s.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(b.PadRight(b.Length + (4 - b.Length % 4) % 4, '='));
    }
}
