using Application.Interfaces;
using Microsoft.Extensions.Options;

namespace API.BackgroundServices;

public class MediaRetentionOptions
{
    public const string Section = "MediaRetention";

    // Tuoi doi cua anh/video (tinh tu CreatedAt)
    public int Months { get; set; } = 6;
    // Chu ky quet
    public int IntervalHours { get; set; } = 6;
    // So ban ghi xoa moi lan SaveChanges, tranh 1 transaction qua lon
    public int BatchSize { get; set; } = 500;
}

// Xoa anh, video va phien chup (file + ban ghi) qua tuoi doi MediaRetention:Months.
public class MediaCleanupWorker : BackgroundService
{
    // Ham xoa 1 lo cua tung loai media, lay tu scope rieng
    private delegate Task<(int Scanned, int Deleted)> DeleteBatch(IServiceProvider sp, DateTime cutoff, int batchSize, CancellationToken ct);

    private static readonly (string Name, DeleteBatch Delete)[] Media =
    {
        ("ảnh", (sp, cutoff, size, ct) => sp.GetRequiredService<IPhotoServices>().DeleteExpiredAsync(cutoff, size, ct)),
        ("video", (sp, cutoff, size, ct) => sp.GetRequiredService<IVideoService>().DeleteExpiredAsync(cutoff, size, ct)),
        ("phiên chụp", (sp, cutoff, size, ct) => sp.GetRequiredService<ISessionService>().DeleteExpiredAsync(cutoff, size, ct)),
    };

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<MediaCleanupWorker> _logger;
    private readonly IOptionsMonitor<MediaRetentionOptions> _options;

    public MediaCleanupWorker(
        IServiceProvider serviceProvider,
        ILogger<MediaCleanupWorker> logger,
        IOptionsMonitor<MediaRetentionOptions> options)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _options = options;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Doi app khoi dong xong roi moi quet
        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            var opt = _options.CurrentValue;
            var cutoff = DateTime.UtcNow.AddMonths(-Math.Max(1, opt.Months));
            var batchSize = Math.Max(1, opt.BatchSize);

            foreach (var (name, delete) in Media)
            {
                try
                {
                    await CleanupAsync(name, delete, cutoff, batchSize, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    // Loi 1 loai khong chan loai con lai
                    _logger.LogError(ex, "Lỗi xoá {Media} hết hạn", name);
                }
            }

            await Task.Delay(TimeSpan.FromHours(Math.Max(1, opt.IntervalHours)), stoppingToken);
        }
    }

    private async Task CleanupAsync(string name, DeleteBatch delete, DateTime cutoff, int batchSize, CancellationToken ct)
    {
        var total = 0;
        var skipped = 0;

        while (!ct.IsCancellationRequested)
        {
            // Scope moi cho moi lo: DbContext khong phinh to theo so ban ghi da xoa
            using var scope = _serviceProvider.CreateScope();
            var (scanned, deleted) = await delete(scope.ServiceProvider, cutoff, batchSize, ct);
            total += deleted;
            skipped += scanned - deleted;

            // Het, hoac ca lo deu xoa loi (lan sau lai lay dung lo do) => dung
            if (scanned < batchSize || deleted == 0) break;
        }

        if (total > 0 || skipped > 0)
            _logger.LogInformation("Đã xoá {Total} {Media} tạo trước {Cutoff:u}; {Skipped} {Media} xoá file lỗi, thử lại lần sau",
                total, name, cutoff, skipped, name);
    }
}
