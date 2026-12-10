using API.BackgroundServices;
using API.Hubs;
using API.Security;
using Application.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.HttpOverrides;
using API.Installers;
using Application.DTOs.Identites.Payment;
using Application.Interfaces;
using Application.Services;
using Domain.Entities;
using Infrastructure;
using Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using System.Threading.RateLimiting;
using Shared.Results;

var builder = WebApplication.CreateBuilder(args);

// ============================================================
// 1. Đăng ký services
// ============================================================

// CORS cho Frontend (danh sách origin lấy từ cấu hình Cors:AllowedOrigins)
var frontendOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(frontendOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Controllers + Swagger
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new DateTimeConverter());
    });
builder.Services.AddEndpointsApiExplorer();

// WebSocket (SignalR) cho booth: thông báo thanh toán EPAY, đẩy cấu hình ngay lập tức
builder.Services.AddSignalR()
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(new DateTimeConverter());
    });
builder.Services.AddSingleton<IBoothNotifier, SignalRBoothNotifier>();
// Swagger (JWT Bearer, AllowAnonymous): API/Installers/SwaggerInstaller.cs

// Cấu hình
builder.Services.Configure<EpayOptions>(builder.Configuration.GetSection("Epay"));
builder.Services.Configure<BoothSecurityOptions>(builder.Configuration.GetSection(BoothSecurityOptions.Section));

// Infrastructure (đã có DbContext + Services bên trong)
builder.Services.AddInfrastructure(builder.Configuration);

// Identity + dịch vụ, repository, handler phân quyền (Infrastructure)
builder.Services.AddIdentityInfrastructure();

// JWT + policy (API/Installers)
// Phải gọi SAU AddIdentityInfrastructure để JWT là scheme mặc định, không bị cookie của Identity ghi đè
builder.Services.InstallServicesInAssembly(builder.Configuration);

// Xác thực booth (HMAC-SHA256) cho kênh realtime. Không đổi scheme mặc định (JWT cho admin).
builder.Services.AddMemoryCache();
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, BoothAuthenticationHandler>(BoothAuthDefaults.Scheme, null);

// Chạy sau reverse proxy (Nginx/IIS) giữ TLS: tin X-Forwarded-Proto để Request.IsHttps đúng.
// Mặc định chỉ tin proxy ở loopback; proxy ở máy khác thì thêm vào KnownProxies/KnownNetworks.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
});

// Rate limit endpoint public khach tai media, theo IP: anh 30, video/clip goc 120 (request Range khi phat/tua), trang phien + zip 30 request/phut
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    void AddPerIp(string policy, int permitPerMinute) =>
        options.AddPolicy(policy, httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = permitPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
    AddPerIp(ShareRateLimit.Photo, 30);
    AddPerIp(ShareRateLimit.Video, 120);
    AddPerIp(ShareRateLimit.Session, 30);
});

// Background service
builder.Services.AddHostedService<BoothMonitorWorker>();
builder.Services.Configure<MediaRetentionOptions>(builder.Configuration.GetSection(MediaRetentionOptions.Section));
builder.Services.AddHostedService<MediaCleanupWorker>();

// HttpClient gọi EPAY
builder.Services.AddHttpClient<IEPAYClientService, EPAYClientService>(c =>
{
    c.Timeout = TimeSpan.FromSeconds(30);
})
.ConfigurePrimaryHttpMessageHandler(() =>
{
    var handler = new HttpClientHandler();
    if (builder.Environment.IsDevelopment())
    {
        // Chỉ bỏ qua kiểm tra chứng chỉ ở môi trường Development
        handler.ServerCertificateCustomValidationCallback =
            (msg, cert, chain, errors) => true;
    }
    return handler;
});

var app = builder.Build();

// Tự áp dụng migration EF Core còn thiếu khi khởi động (tắt bằng biến môi trường Database__AutoMigrate=false).
// Migration lỗi => app dừng luôn, không chạy tiếp với schema sai.
if (app.Configuration.GetValue("Database:AutoMigrate", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var pending = db.Database.GetPendingMigrations().ToList();
    if (pending.Count > 0)
    {
        app.Logger.LogInformation("Áp dụng {Count} migration: {Names}", pending.Count, string.Join(", ", pending));
        db.Database.Migrate();
        app.Logger.LogInformation("Migration xong");
    }
}

if (string.IsNullOrWhiteSpace(app.Configuration[$"{BoothSecurityOptions.Section}:MasterKey"]))
    app.Logger.LogError("Chưa cấu hình BoothSecurity:MasterKey: booth sẽ không cấp secret / kết nối realtime được");

app.UseForwardedHeaders();

// ============================================================
// 2. Middleware pipeline (thứ tự có ý nghĩa)
// ============================================================

if (app.Environment.IsDevelopment())
{
    app.UseSwagger(c =>
    {
        // Ghi địa chỉ server vào swagger.json => Postman tự điền baseUrl khi sync (thay vì "/")
        c.PreSerializeFilters.Add((doc, req) =>
            doc.Servers = new List<Microsoft.OpenApi.OpenApiServer>
            {
                new() { Url = $"{req.Scheme}://{req.Host.Value}" }
            });
    });
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// CORS đứng trước static files và phân quyền
app.UseCors("AllowFrontend");

// Static files: /images và /frame (truy cập công khai)
var imagesPath = Path.Combine(builder.Environment.ContentRootPath, "Images");
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(imagesPath),
    RequestPath = "/images"
});

var topicPath = Path.Combine(builder.Environment.ContentRootPath, "Topic");
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(topicPath),
    RequestPath = "/Topic"
});

var framePath = Path.Combine(builder.Environment.ContentRootPath, "Frame");
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(framePath),
    RequestPath = "/frame"
});

// Xác thực trước, phân quyền sau
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();
app.MapHub<BoothHub>(BoothHub.Path);

app.Run();