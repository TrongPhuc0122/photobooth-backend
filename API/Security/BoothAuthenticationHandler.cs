using System.Security.Claims;
using System.Text.Encodings.Web;
using Application.Interfaces;
using Application.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace API.Security;

public static class BoothAuthDefaults
{
    public const string Scheme = "BoothHmac";
    public const string BoothIdClaim = Shared.Constants.Permissions.BoothIdClaim;

    // Endpoint dung chung: admin (JWT) hoac booth (HMAC) deu goi duoc
    public const string BoothOrUser = "Bearer," + Scheme;
}

public static class BoothClaimsExtensions
{
    // BoothId cua booth da xac thuc HMAC; null neu la user JWT / chua xac thuc
    public static Guid? GetBoothId(this ClaimsPrincipal user)
        => Guid.TryParse(user.FindFirst(BoothAuthDefaults.BoothIdClaim)?.Value, out var id) ? id : null;
}

// Xác thực booth bằng token HMAC-SHA256 trên kênh wss (xem Application/Security/BoothCrypto.cs).
// Token gửi qua header "Authorization: Bearer <token>" hoặc query "access_token" (chỉ cho đường dẫn hub).
// Kiểm tra: HTTPS, định dạng, thời gian (±ClockSkewSeconds), chữ ký, nonce chỉ dùng 1 lần (chống phát lại).
public class BoothAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IBoothSecretStore _secretStore;
    private readonly IMemoryCache _cache;
    private readonly BoothSecurityOptions _security;

    public BoothAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IBoothSecretStore secretStore,
        IMemoryCache cache,
        IOptions<BoothSecurityOptions> security)
        : base(options, logger, encoder)
    {
        _secretStore = secretStore;
        _cache = cache;
        _security = security.Value;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var token = ReadToken();
        // Khong co token, hoac la JWT cua admin (3 phan) o endpoint dung chung => de scheme khac xu ly
        if (string.IsNullOrEmpty(token) || token.Count(c => c == '.') != 3)
            return Task.FromResult(AuthenticateResult.NoResult());

        // Chi kiem tra HTTPS khi thuc su co token booth (khong ghi canh bao cho moi request cua admin)
        if (_security.RequireHttps && !Request.IsHttps)
            return Fail("Kênh booth bắt buộc HTTPS/wss");

        if (!BoothCrypto.TryParseAuthToken(token, out var boothId, out var ts, out var nonce, out var sig))
            return Fail("Token booth sai định dạng");

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        if (Math.Abs(now - ts) > _security.ClockSkewSeconds)
            return Fail($"Token booth {boothId} hết hạn hoặc lệch giờ (ts={ts}, server={now})");

        byte[]? secret;
        try
        {
            secret = _secretStore.GetSecret(boothId);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Không đọc được secret của booth {BoothId}", boothId);
            return Fail("Lỗi đọc secret booth");
        }
        if (secret == null)
            return Fail($"Booth {boothId} không tồn tại hoặc chưa được cấp secret");

        if (!BoothCrypto.VerifySignature(secret, boothId, ts, nonce, sig))
            return Fail($"Sai chữ ký token booth {boothId}");

        // Nonce chỉ dùng 1 lần trong cửa sổ thời gian hợp lệ. Kiểm tra SAU chữ ký để kẻ lạ không làm đầy cache.
        var nonceKey = $"booth-nonce:{boothId:D}:{nonce}";
        if (_cache.TryGetValue(nonceKey, out _))
            return Fail($"Token booth {boothId} đã được dùng (phát lại)");
        _cache.Set(nonceKey, true, TimeSpan.FromSeconds(_security.ClockSkewSeconds * 2 + 5));

        var identity = new ClaimsIdentity(
            new[] { new Claim(BoothAuthDefaults.BoothIdClaim, boothId.ToString("D")) },
            BoothAuthDefaults.Scheme);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), BoothAuthDefaults.Scheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }

    private string? ReadToken()
    {
        var header = Request.Headers.Authorization.ToString();
        if (header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return header["Bearer ".Length..].Trim();

        // Client WebSocket không gửi được header (JS) => cho phép query, nhưng chỉ ở đường dẫn hub
        if (Request.Path.StartsWithSegments(Hubs.BoothHub.Path))
            return Request.Query["access_token"].ToString();

        return null;
    }

    private Task<AuthenticateResult> Fail(string reason)
    {
        Logger.LogWarning("Xác thực booth thất bại: {Reason} ({Ip})", reason, Context.Connection.RemoteIpAddress);
        return Task.FromResult(AuthenticateResult.Fail(reason));
    }
}
