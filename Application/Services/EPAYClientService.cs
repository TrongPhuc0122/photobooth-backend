using System.Text.Json;
using Application.DTOs.Identites.Payment;
using Application.Interfaces;
using Shared.Results;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using QRCoder;

namespace Application.Services;

public class EPAYClientService : IEPAYClientService
{
    private readonly EpayOptions _options;
    private readonly HttpClient _http;

    public EPAYClientService(IOptions<EpayOptions> options, HttpClient http)
    {
        _options = options.Value;
        _http = http;
    }
    public async Task<ServiceResult<RegisterResDto>> RegisterAsync(CreateRegisterReqDto dto)
    {
        if (decimal.Truncate(dto.amount) != dto.amount)
        {
            return ServiceResult<RegisterResDto>.BadRequest("amount phải là số nguyên");
        }

        var plain = JsonSerializer.Serialize(dto);
        var encrypted = Encrypt3DesHex(plain, _options.Key3Des);
        var req = new CreateRequest
        {
            pcode = "9000",
            merchant_code = _options.MerchantCode,
            data = encrypted
        };
        var httpRes = await _http.PostAsJsonAsync(_options.BaseUrl + "registerVA", req);
        var rawBody = await httpRes.Content.ReadAsStringAsync();
        
        if (!httpRes.IsSuccessStatusCode)
        {
            return ServiceResult<RegisterResDto>.InternalServerError(
                $"EPAY trả về {httpRes.StatusCode}: {rawBody}");
        }

        var result = JsonSerializer.Deserialize<RegisterResDto>(rawBody);
        
        if (result is null)
        {
            return ServiceResult<RegisterResDto>.InternalServerError("EPAY trả về dữ liệu không đọc được");
        }

        return ServiceResult<RegisterResDto>.Success(result);
    }

    public async Task<ServiceResult<MappingResDto>> MappingAsync(bool isMapping_map_id, string id)
    {
        try
        {
            bool isRequestId = id.StartsWith(_options.MerchantCode + "_", StringComparison.Ordinal);

            if (isRequestId && isMapping_map_id)
                return ServiceResult<MappingResDto>.BadRequest("map_id không thể là request_id");
            if (!isRequestId && !isMapping_map_id)
                return ServiceResult<MappingResDto>.BadRequest("request_id phải bắt đầu bằng merchant_code");

            var key   = isMapping_map_id ? "map_id" : "request_id";
            var plain = JsonSerializer.Serialize(new Dictionary<string, string> { [key] = id });
            var encrypted = Encrypt3DesHex(plain, _options.Key3Des);

            var req = new CreateRequest
            {
                pcode = isMapping_map_id ? "9098" : "9099",
                merchant_code = _options.MerchantCode,
                data = encrypted
            };
            if(isMapping_map_id) req.pcode = "9098";
            
            var httpRes = await _http.PostAsJsonAsync(_options.BaseUrl + "registerVA", req);
            var rawBody = await httpRes.Content.ReadAsStringAsync();
            
            if (!httpRes.IsSuccessStatusCode)
            {
                return ServiceResult<MappingResDto>.InternalServerError(
                    $"EPAY trả về {httpRes.StatusCode}: {rawBody}");
            }

            var result = JsonSerializer.Deserialize<MappingResDto>(rawBody);
            
            if (result is null)
            {
                return ServiceResult<MappingResDto>.InternalServerError("EPAY trả về dữ liệu không đọc được");
            }

            return ServiceResult<MappingResDto>.Success(result);
        }
        catch(KeyNotFoundException ex)
        {
            return ServiceResult<MappingResDto>.InternalServerError($"Lỗi gọi API {ex}");
        }
    }

    public async Task<ServiceResult<CancelDto>> CancelAsync(CreateCancelDto dto)
    {
        if (string.IsNullOrWhiteSpace(_options.CancelPcode))
        {
            // Trước đây gửi pcode 9000 (= đăng ký VA) nên lệnh "huỷ" thực chất là đăng ký thêm VA
            return ServiceResult<CancelDto>.InternalServerError("Chưa cấu hình Epay:CancelPcode, không gửi lệnh huỷ VA");
        }
        try
        {
            var plain = JsonSerializer.Serialize(dto);
            var encrypted = Encrypt3DesHex(plain, _options.Key3Des);
            var req = new CreateRequest
            {
                pcode = _options.CancelPcode,
                merchant_code = _options.MerchantCode,
                data = encrypted
            };

            
            var httpRes = await _http.PostAsJsonAsync(_options.BaseUrl + "registerVA", req);
            var rawBody = await httpRes.Content.ReadAsStringAsync();

            
            if (!httpRes.IsSuccessStatusCode)
            {
                return ServiceResult<CancelDto>.InternalServerError(
                    $"EPAY trả về {httpRes.StatusCode}: {rawBody}");
            }

            var result = JsonSerializer.Deserialize<CancelDto>(rawBody);
            
            if (result is null)
            {
                return ServiceResult<CancelDto>.InternalServerError("EPAY trả về dữ liệu không đọc được");
            }

            return ServiceResult<CancelDto>.Success(result);

        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return ServiceResult<CancelDto>.InternalServerError($"Lỗi gọi API huỷ VA: {ex.Message}");
        }
    }
    private static string Encrypt3DesHex(string plain, string key)
    {
        if (key.Length != 24)
            throw new ArgumentException("Key phải có 24 ký tự");

        using var des = TripleDES.Create();
        des.Key = Encoding.ASCII.GetBytes(key);
        des.Mode = CipherMode.ECB;
        des.Padding = PaddingMode.PKCS7;

        using var encryptor = des.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plain);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        return Convert.ToHexString(cipherBytes).ToLowerInvariant();
    }
}
