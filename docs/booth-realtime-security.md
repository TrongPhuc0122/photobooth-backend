# Kênh realtime booth: bảo mật

Booth nhận thông báo thanh toán EPAY (`PaymentPaid`) và lệnh đổi cấu hình (`SettingChanged`) qua SignalR tại `/hubs/booth`.

Kênh này được bảo vệ bằng 2 việc:

1. **wss (TLS):** mã hoá toàn bộ đường truyền. Server từ chối kết nối không phải HTTPS (`BoothSecurity:RequireHttps = true`).
2. **Xác thực booth:** mỗi booth có một secret riêng và dùng nó ký token khi kết nối. Nhờ vậy không ai giả làm booth khác để nhận thông báo thanh toán của booth đó được.

## 1. Cấp secret cho booth

Admin gọi `POST /api/booths/{boothId}/secret` (cần JWT). Response trả về `{ "boothId": "...", "secret": "<base64 32 byte>" }`.

- Secret **chỉ hiện một lần**. Nhập ngay vào cấu hình booth và lưu ở chỗ an toàn. Không ghi vào log.
- Gọi lại endpoint này sẽ thu hồi secret cũ, nên booth phải cập nhật secret mới.

## 2. Token kết nối

Mỗi lần kết nối, kể cả kết nối lại, phải tạo một token **mới**:

```
ts    = unix time (giây, UTC)
nonce = 16 byte ngẫu nhiên, viết hex thường
sig   = base64url( HMAC-SHA256(secret, "{boothId}|{ts}|{nonce}") )
token = "{boothId}.{ts}.{nonce}.{sig}"
```

Gửi token qua header `Authorization: Bearer <token>`.

Server từ chối nếu token sai chữ ký, lệch giờ quá 60 giây hoặc đã dùng rồi. Vì vậy đồng hồ booth phải đồng bộ NTP.

> **Bắt buộc `SkipNegotiation = true` và transport WebSockets.** Nếu không, cùng một token bị gửi 2 lần và lần thứ hai bị chặn.

## 3. Sự kiện

| Event | Dữ liệu (JSON) |
|---|---|
| `PaymentPaid` | `paymentId, mapId, amount, status, referenceId, paidAt` |
| `SettingChanged` | `setting` (SettingDto), `applyImmediately`, `sentAt` |

Booth gửi lên server: `ConfirmSetting(settingId)` để báo đã áp dụng cấu hình xong. Kết quả trả về là `bool`.

## 4. Ví dụ client .NET

Cần package `Microsoft.AspNetCore.SignalR.Client`. Copy `Application/Security/BoothCrypto.cs` sang project booth.

```csharp
var secret = Convert.FromBase64String(secretBase64);

var connection = new HubConnectionBuilder()
    .WithUrl("https://api.example.com/hubs/booth", o =>
    {
        o.SkipNegotiation = true;
        o.Transports = HttpTransportType.WebSockets;
        o.AccessTokenProvider = () => Task.FromResult<string?>(
            BoothCrypto.CreateAuthToken(secret, boothId, DateTimeOffset.UtcNow));
    })
    .WithAutomaticReconnect()
    .Build();

connection.On<JsonElement>("PaymentPaid", data => { /* chuyển màn hình chụp */ });
connection.On<JsonElement>("SettingChanged", async data =>
{
    // áp dụng cấu hình...
    await connection.InvokeAsync<bool>("ConfirmSetting", data.GetProperty("setting").GetProperty("settingId").GetInt32());
});

await connection.StartAsync();
```

## 5. Cấu hình server

```json
"BoothSecurity": { "RequireHttps": true, "ClockSkewSeconds": 60 }
```

Secret của booth được mã hoá trước khi lưu DB bằng `BoothSecurity:MasterKey` (base64 của 32 byte ngẫu nhiên). Khoá này **không** được ghi vào appsettings:
- **Dev:** `dotnet user-secrets set "BoothSecurity:MasterKey" "<key>" --project API`
- **Production:** đặt biến môi trường `BoothSecurity__MasterKey`

Nếu mất MasterKey thì phải cấp lại secret cho mọi booth.

**Reverse proxy:** nếu TLS kết thúc ở Nginx hoặc IIS, proxy phải chuyển tiếp WebSocket và gửi header `X-Forwarded-Proto: https`.
