using System.Security.Cryptography;
using System.Text;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Application.Security;
using Domain.Entities;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Application.Services;

// Secret booth lưu ở cột Booths.SecretCipher dạng base64(iv | ciphertext | tag),
// mã hoá AES-256-GCM bằng BoothSecurity:MasterKey, AAD = boothId (chép cột sang booth khác sẽ không giải mã được).
public class BoothSecretStore : IBoothSecretStore
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private readonly IGenericRepository<Booths, Guid> _boothRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMemoryCache _cache;
    private readonly BoothSecurityOptions _options;

    public BoothSecretStore(
        IGenericRepository<Booths, Guid> boothRepository,
        IUnitOfWork unitOfWork,
        IMemoryCache cache,
        IOptions<BoothSecurityOptions> options)
    {
        _boothRepository = boothRepository;
        _unitOfWork = unitOfWork;
        _cache = cache;
        _options = options.Value;
    }

    private static string CacheKey(Guid boothId) => $"booth-secret:{boothId:D}";

    public async Task<string> RotateAsync(Guid boothId)
    {
        var booth = _boothRepository.Query().FirstOrDefault(b => b.BoothId == boothId);
        if (booth == null || booth.IsDeleted)
            throw new KeyNotFoundException($"Booth {boothId} không tồn tại");

        var secret = BoothCrypto.GenerateSecret();
        try
        {
            booth.SecretCipher = Protect(secret, boothId);
            await _unitOfWork.SaveChangesAsync();
            _cache.Remove(CacheKey(boothId));
            return Convert.ToBase64String(secret);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
        }
    }

    public byte[]? GetSecret(Guid boothId)
    {
        if (_cache.TryGetValue(CacheKey(boothId), out byte[]? cached))
            return cached;

        var cipher = _boothRepository.Query()
            .Where(b => b.BoothId == boothId && !b.IsDeleted)
            .Select(b => b.SecretCipher)
            .FirstOrDefault();
        if (string.IsNullOrEmpty(cipher))
            return null;

        var secret = Unprotect(cipher, boothId);
        _cache.Set(CacheKey(boothId), secret, CacheTtl);
        return secret;
    }

    private const int MasterKeySize = 32, IvSize = 12, TagSize = 16;

    private byte[] MasterKey()
    {
        byte[] key;
        try { key = Convert.FromBase64String(_options.MasterKey ?? string.Empty); }
        catch (FormatException) { key = Array.Empty<byte>(); }
        if (key.Length != MasterKeySize)
            throw new InvalidOperationException("Thiếu hoặc sai cấu hình BoothSecurity:MasterKey (cần base64 của 32 byte)");
        return key;
    }

    private string Protect(byte[] secret, Guid boothId)
    {
        var iv = RandomNumberGenerator.GetBytes(IvSize);
        var ct = new byte[secret.Length];
        var tag = new byte[TagSize];
        using (var gcm = new AesGcm(MasterKey(), TagSize))
            gcm.Encrypt(iv, secret, ct, tag, Encoding.UTF8.GetBytes(boothId.ToString("D")));
        return Convert.ToBase64String([.. iv, .. ct, .. tag]);
    }

    private byte[] Unprotect(string cipher, Guid boothId)
    {
        var raw = Convert.FromBase64String(cipher);
        var pt = new byte[raw.Length - IvSize - TagSize];
        using var gcm = new AesGcm(MasterKey(), TagSize);
        gcm.Decrypt(
            raw.AsSpan(0, IvSize),
            raw.AsSpan(IvSize, pt.Length),
            raw.AsSpan(raw.Length - TagSize),
            pt,
            Encoding.UTF8.GetBytes(boothId.ToString("D")));
        return pt;
    }
}
