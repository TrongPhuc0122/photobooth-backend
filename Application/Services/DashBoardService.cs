using Application.DTOs.Identites;
using Application.DTOs.Identites.Booths;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Domain.Entities;
using Shared;
using Shared.Results;

namespace Application.Services;

// Quy ước thời gian:
// - DB lưu CreatedAt theo UTC (DateTime.UtcNow).
// - Dashboard tính giờ, ngày, tuần, tháng theo giờ Việt Nam (UTC+7, không có giờ mùa hè, giống PaymentConstants.NowVn).
// - Mọi khoảng thời gian là nửa mở [from, to): from tính, to không tính.
// - Khoảng thời gian được chia thành các "bucket" (giờ/ngày/tuần/tháng/quý/năm); bucket không có doanh thu vẫn có điểm = 0.
public class DashBoardService : IDashBoardService
{
    private static readonly TimeSpan VnOffset = TimeSpan.FromHours(7);

    // Chặn số điểm khi frontend tự chọn độ chia (vd xem 5 năm theo giờ)
    private const int MaxPoints = 366;

    private readonly IGenericRepository<Booths, Guid> _boothRepository;
    private readonly IGenericRepository<Invoice, int> _invoiceRepository;
    private readonly IGenericRepository<Branch, int> _branchRepository;

    public DashBoardService(
        IGenericRepository<Booths, Guid> boothRepository,
        IGenericRepository<Invoice, int> invoiceRepository,
        IGenericRepository<Branch, int> branchRepository)
    {
        _boothRepository = boothRepository;
        _invoiceRepository = invoiceRepository;
        _branchRepository = branchRepository;
    }

    // API
    #region Today Summary
    public async Task<ServiceResult<TodayRevenueDto>> GetTodaySummary()
    {
        DateTime nowVn = NowVn();
        DateTime todayVn = nowVn.Date;
        var invoices = await LoadInvoices(todayVn, nowVn.AddTicks(1));
        var yesterday = await LoadInvoices(todayVn.AddDays(-1), todayVn);

        var TodayRevenue = invoices.Sum(i => i.FinalPrice);
        var YesterdayRevenue = yesterday.Sum(i => i.FinalPrice);
        var result = new TodayRevenueDto
        {
            FinalPrice = TodayRevenue,
            TransactionCount = invoices.Count,
            YesterdayFinalPrice = YesterdayRevenue,
            // So với hôm qua: chia cho doanh thu hôm qua (mốc so sánh)
            ComparePercent = YesterdayRevenue == 0
                            ? 0.0f
                            : (float)((TodayRevenue - YesterdayRevenue) / YesterdayRevenue * 100m)
        };
        return ServiceResult<TodayRevenueDto>.Success(result);
    }
    #endregion

    #region  Line Chart
    // Giữ nguyên dạng dữ liệu cũ cho Last7Days (frontend đang dùng), thêm điểm 0
    public async Task<ServiceResult<List<DailyRevenuePoint>>> Get7DaysDashboard()
    {
        PresetRange(DashBoardQuery.Last7Days, out var from, out var to, out _);
        var invoices = await LoadInvoices(from, to);
        var byDay = Summarize(invoices, DashBoardGranularity.Day);

        var result = Buckets(from, to, DashBoardGranularity.Day, int.MaxValue)
            .Select(b =>
            {
                byDay.TryGetValue(b.Key, out var v);
                return new DailyRevenuePoint { Date = b.Key, FinalPrice = v.Sum, TransactionCount = v.Count };
            })
            .ToList();
        return ServiceResult<List<DailyRevenuePoint>>.Success(result);
    }

    // Giữ nguyên dạng dữ liệu cũ cho Last6Months (frontend đang dùng), thêm điểm 0
    public async Task<ServiceResult<MonthlyRevenueDto>> Get6MonthsDashboard()
    {
        PresetRange(DashBoardQuery.Last6Months, out var from, out var to, out _);
        var invoices = await LoadInvoices(from, to);
        var byMonth = Summarize(invoices, DashBoardGranularity.Month);

        var monthlyResult = Buckets(from, to, DashBoardGranularity.Month, int.MaxValue)
            .Select(b =>
            {
                byMonth.TryGetValue(b.Key, out var v);
                return new MonthlyRevenuePoint { Year = b.Key.Year, Month = b.Key.Month, FinalPrice = v.Sum };
            })
            .ToList();

        decimal totalRevenue = invoices.Sum(i => i.FinalPrice);
        decimal totalRevenueThisMonth = monthlyResult[^1].FinalPrice;
        decimal totalRevenueLastMonth = monthlyResult[^2].FinalPrice;

        var result = new MonthlyRevenueDto
        {
            DataPoints = monthlyResult,
            Total6Months = totalRevenue,
            AveragePerMonth = totalRevenue / monthlyResult.Count,
            CurrentMonthRevenue = totalRevenueThisMonth,
            CompareWithLastMonth = totalRevenueLastMonth == 0
                                    ? 0m
                                    : (totalRevenueThisMonth - totalRevenueLastMonth) / totalRevenueLastMonth * 100m
        };
        return ServiceResult<MonthlyRevenueDto>.Success(result);
    }

    // range=Custom: From/To do người dùng chọn
    public async Task<ServiceResult<CustomRevenueDto>> GetDashboard(DateTime From, DateTime To,
        DashBoardGranularity granularity = DashBoardGranularity.Auto)
    {
        var (from, to) = CustomRange(From, To);
        if (granularity == DashBoardGranularity.Auto)
            granularity = AutoGranularity(from, to);
        return await RevenueSeries(from, to, granularity);
    }

    // range=Today, Last30Days, ThisMonth, ThisYear (và cả Last7Days, Last6Months nếu muốn dạng mới)
    public async Task<ServiceResult<CustomRevenueDto>> GetRevenueByPreset(DashBoardQuery range,
        DashBoardGranularity granularity = DashBoardGranularity.Auto)
    {
        if (!PresetRange(range, out var from, out var to, out var defaultGranularity))
            return ServiceResult<CustomRevenueDto>.BadRequest("Invalid range");
        if (granularity == DashBoardGranularity.Auto)
            granularity = defaultGranularity;
        return await RevenueSeries(from, to, granularity);
    }

    private async Task<ServiceResult<CustomRevenueDto>> RevenueSeries(DateTime from, DateTime to,
        DashBoardGranularity granularity)
    {
        var buckets = Buckets(from, to, granularity, MaxPoints + 1);
        if (buckets.Count > MaxPoints)
            return ServiceResult<CustomRevenueDto>.BadRequest(
                $"Khoảng thời gian quá dài để chia theo {granularity} (tối đa {MaxPoints} điểm)");

        var invoices = await LoadInvoices(from, to);
        var byBucket = Summarize(invoices, granularity);
        bool multiDay = to.AddTicks(-1).Date > from.Date;

        var points = buckets
            .Select(b =>
            {
                byBucket.TryGetValue(b.Key, out var v);
                return new CustomRevenuePoint
                {
                    Label = Label(b, granularity, multiDay),
                    Start = b.Start,
                    End = b.End,
                    FinalPrice = v.Sum,
                    TransactionCount = v.Count
                };
            })
            .ToList();

        decimal totalRevenue = invoices.Sum(i => i.FinalPrice);
        var result = new CustomRevenueDto
        {
            Granularity = granularity.ToString(),
            DataPoints = points,
            TotalRevenue = totalRevenue,
            TransactionCount = invoices.Count,
            AveragePerPeriod = points.Count > 0 ? totalRevenue / points.Count : 0m
        };
        return ServiceResult<CustomRevenueDto>.Success(result);
    }
    #endregion

    #region Bar Chart
    public async Task<ServiceResult<List<BoothRevenueDto>>> GetTopBoothsByPreset(DashBoardQuery range)
    {
        if (!PresetRange(range, out var from, out var to, out _))
            return ServiceResult<List<BoothRevenueDto>>.BadRequest("Invalid range");
        return ServiceResult<List<BoothRevenueDto>>.Success(await TopBooths(from, to));
    }

    public async Task<ServiceResult<List<BoothRevenueDto>>> GetTopBoothsInCustom(DateTime From, DateTime To)
    {
        var (from, to) = CustomRange(From, To);
        return ServiceResult<List<BoothRevenueDto>>.Success(await TopBooths(from, to));
    }

    private async Task<List<BoothRevenueDto>> TopBooths(DateTime fromVn, DateTime toVn)
    {
        var invoices = await LoadInvoices(fromVn, toVn);
        var booths = await LoadBooths();
        var totalRevenue = invoices.Sum(i => i.FinalPrice);

        return invoices
            .GroupBy(i => i.BoothId)
            .Select(g => new BoothRevenueDto
            {
                BoothId = g.Key,
                BoothName = booths.FirstOrDefault(b => b.BoothId == g.Key)?.BoothName ?? "",
                FinalPrice = g.Sum(i => i.FinalPrice),
                TransactionCount = g.Count(),
                Percent = totalRevenue > 0 ? (float)(g.Sum(i => i.FinalPrice) / totalRevenue) * 100f : 0f
            })
            .OrderByDescending(b => b.FinalPrice)
            .Take(5)
            .ToList();
    }
    #endregion

    #region  Pie Chart
    public async Task<ServiceResult<List<PaymentMethodRevenueDto>>> GetPaymentMethodByPreset(DashBoardQuery range)
    {
        if (!PresetRange(range, out var from, out var to, out _))
            return ServiceResult<List<PaymentMethodRevenueDto>>.BadRequest("Invalid range");
        return ServiceResult<List<PaymentMethodRevenueDto>>.Success(await ByPaymentMethod(from, to));
    }

    public async Task<ServiceResult<List<PaymentMethodRevenueDto>>> GetPaymentMethodInCustom(DateTime From, DateTime To)
    {
        var (from, to) = CustomRange(From, To);
        return ServiceResult<List<PaymentMethodRevenueDto>>.Success(await ByPaymentMethod(from, to));
    }

    private async Task<List<PaymentMethodRevenueDto>> ByPaymentMethod(DateTime fromVn, DateTime toVn)
    {
        var invoices = await LoadInvoices(fromVn, toVn);
        var totalRevenue = invoices.Sum(i => i.FinalPrice);
        return invoices
            .GroupBy(i => i.PaymentMethod)
            .OrderBy(g => g.Key)
            .Select(g => new PaymentMethodRevenueDto
            {
                PaymentMethod = g.Key,
                FinalPrice = g.Sum(i => i.FinalPrice),
                TransactionCount = g.Count(),
                Percent = totalRevenue > 0 ? (float)(g.Sum(i => i.FinalPrice) / totalRevenue) * 100f : 0f
            })
            .ToList();
    }
    #endregion

    #region Time ranges (giờ VN, nửa mở [from, to))
    private static DateTime NowVn() => DateTime.UtcNow + VnOffset;

    // Các range có sẵn: đều kết thúc ở thời điểm hiện tại (không tạo điểm 0 cho tương lai).
    // defaultGranularity: độ chia mặc định của range khi frontend không chọn.
    private static bool PresetRange(DashBoardQuery range,
        out DateTime from, out DateTime to, out DashBoardGranularity defaultGranularity)
    {
        DateTime nowVn = NowVn();
        DateTime today = nowVn.Date;
        DateTime startOfMonth = new DateTime(today.Year, today.Month, 1);
        to = nowVn.AddTicks(1);
        (from, defaultGranularity) = range switch
        {
            DashBoardQuery.Today       => (today,                    DashBoardGranularity.Hour),
            DashBoardQuery.Last7Days   => (today.AddDays(-6),        DashBoardGranularity.Day),
            DashBoardQuery.Last30Days  => (today.AddDays(-29),       DashBoardGranularity.Day),
            DashBoardQuery.ThisMonth   => (startOfMonth,             DashBoardGranularity.Day),
            DashBoardQuery.Last6Months => (startOfMonth.AddMonths(-5), DashBoardGranularity.Month),
            DashBoardQuery.ThisYear    => (new DateTime(today.Year, 1, 1), DashBoardGranularity.Month),
            _                          => (default(DateTime),        DashBoardGranularity.Auto)
        };
        return defaultGranularity != DashBoardGranularity.Auto;
    }

    // From/To do người dùng chọn, hiểu theo giờ VN.
    // To chỉ có ngày (00:00) thì tính trọn ngày đó: 01/12 -> 10/12 lấy hết ngày 10/12.
    private static (DateTime From, DateTime To) CustomRange(DateTime from, DateTime to)
    {
        DateTime fromVn = ToVnInput(from);
        DateTime toVn = ToVnInput(to);
        DateTime toExclusive = toVn.TimeOfDay == TimeSpan.Zero ? toVn.AddDays(1) : toVn.AddTicks(1);
        return (fromVn, toExclusive);
    }

    // Chuỗi có 'Z' hoặc offset được ASP.NET đọc thành thời điểm tuyệt đối: quy về giờ VN.
    // Chuỗi không có múi giờ ("2026-12-01") coi như đã là giờ VN.
    private static DateTime ToVnInput(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => DateTime.SpecifyKind(value + VnOffset, DateTimeKind.Unspecified),
        DateTimeKind.Local => DateTime.SpecifyKind(value.ToUniversalTime() + VnOffset, DateTimeKind.Unspecified),
        _ => value
    };

    // Chọn độ chia theo số ngày lịch, để biểu đồ có khoảng 7 - 60 điểm
    private static DashBoardGranularity AutoGranularity(DateTime from, DateTime to)
    {
        int days = (to.AddTicks(-1).Date - from.Date).Days + 1;
        return days <= 2    ? DashBoardGranularity.Hour      // <= 48 điểm
             : days <= 62   ? DashBoardGranularity.Day       // <= 62 điểm
             : days <= 182  ? DashBoardGranularity.Week      // <= 27 điểm
             : days <= 1096 ? DashBoardGranularity.Month     // <= 37 điểm
             : days <= 2922 ? DashBoardGranularity.Quarter   // <= 33 điểm
             : DashBoardGranularity.Year;
    }
    #endregion

    #region Buckets
    // Key: đầu bucket đầy đủ (dùng để gom nhóm).
    // Start/End: bucket cắt theo [from, to), vd tuần đầu chỉ tính từ ngày from.
    private readonly record struct Bucket(DateTime Key, DateTime Start, DateTime End);

    // Đầu bucket chứa thời điểm t. Tuần bắt đầu từ thứ Hai.
    private static DateTime BucketStart(DateTime t, DashBoardGranularity g) => g switch
    {
        DashBoardGranularity.Hour    => new DateTime(t.Year, t.Month, t.Day, t.Hour, 0, 0),
        DashBoardGranularity.Day     => t.Date,
        DashBoardGranularity.Week    => t.Date.AddDays(-(((int)t.DayOfWeek + 6) % 7)),
        DashBoardGranularity.Month   => new DateTime(t.Year, t.Month, 1),
        DashBoardGranularity.Quarter => new DateTime(t.Year, (t.Month - 1) / 3 * 3 + 1, 1),
        DashBoardGranularity.Year    => new DateTime(t.Year, 1, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(g), g, null)
    };

    private static DateTime NextBucket(DateTime start, DashBoardGranularity g) => g switch
    {
        DashBoardGranularity.Hour    => start.AddHours(1),
        DashBoardGranularity.Day     => start.AddDays(1),
        DashBoardGranularity.Week    => start.AddDays(7),
        DashBoardGranularity.Month   => start.AddMonths(1),
        DashBoardGranularity.Quarter => start.AddMonths(3),
        DashBoardGranularity.Year    => start.AddYears(1),
        _ => throw new ArgumentOutOfRangeException(nameof(g), g, null)
    };

    // Tất cả bucket phủ [from, to), dừng khi đủ limit (để chặn số điểm quá lớn)
    private static List<Bucket> Buckets(DateTime from, DateTime to, DashBoardGranularity g, int limit)
    {
        var list = new List<Bucket>();
        for (DateTime key = BucketStart(from, g); key < to && list.Count < limit; key = NextBucket(key, g))
        {
            DateTime next = NextBucket(key, g);
            list.Add(new Bucket(key, key < from ? from : key, next > to ? to : next));
        }
        return list;
    }

    // Tổng tiền và số giao dịch theo từng bucket
    private static Dictionary<DateTime, (decimal Sum, int Count)> Summarize(
        List<InvoiceDashboardDto> invoices, DashBoardGranularity g)
    {
        return invoices
            .GroupBy(i => BucketStart(i.CreatedAt, g))
            .ToDictionary(grp => grp.Key, grp => (grp.Sum(i => i.FinalPrice), grp.Count()));
    }

    private static string Label(Bucket b, DashBoardGranularity g, bool multiDay)
    {
        DateTime lastDay = b.End.AddTicks(-1).Date;
        return g switch
        {
            DashBoardGranularity.Hour    => multiDay ? b.Key.ToString("dd/MM HH:00") : b.Key.ToString("HH:00"),
            DashBoardGranularity.Day     => b.Key.ToString("yyyy-MM-dd"),
            DashBoardGranularity.Week    => $"{b.Start:dd/MM}–{lastDay:dd/MM}",
            DashBoardGranularity.Month   => $"{b.Key.Month:D2}/{b.Key.Year}",
            DashBoardGranularity.Quarter => $"Q{(b.Key.Month - 1) / 3 + 1}/{b.Key.Year}",
            DashBoardGranularity.Year    => b.Key.Year.ToString(),
            _ => b.Key.ToString("yyyy-MM-dd")
        };
    }
    #endregion

    // Load data
    // fromVn/toVn là giờ VN; DB lưu UTC nên đổi khoảng sang UTC để lọc,
    // rồi đổi CreatedAt của kết quả về giờ VN để gom theo giờ/ngày/tháng cho đúng.
    private Task<List<InvoiceDashboardDto>> LoadInvoices(DateTime fromVn, DateTime toVn)
    {
        DateTime fromUtc = fromVn - VnOffset;
        DateTime toUtc = toVn - VnOffset;
        var result = _invoiceRepository.Query()
        .Where(i => i.CreatedAt >= fromUtc && i.CreatedAt < toUtc && i.FlowStatus)
        .Select(i => new InvoiceDashboardDto
        {
            FinalPrice = i.FinalPrice,
            CreatedAt = i.CreatedAt,
            PaymentMethod = i.PaymentMethod,
            BoothId = i.BoothId
        })
        .ToList();
        foreach (var invoice in result)
            invoice.CreatedAt += VnOffset;
        return Task.FromResult(result);
    }

    private Task<List<BoothDashboardDto>> LoadBooths()
    {
        var result = _boothRepository.Query()
                        .Select(b => new BoothDashboardDto
                        {
                            BoothId = b.BoothId,
                            BoothName = b.BoothName,
                            BranchId = b.BranchId,
                            Status = b.BoothHealth != null ? b.BoothHealth.Status : Status.OFFLINE,
                            BoothIp = b.BoothIp
                        })
                        .OrderBy(b => b.Status == Status.ERROR ? 1
                                    : b.Status == Status.OFFLINE ? 2
                                    : b.Status == Status.ONLINE ? 3
                                    : 4)
                        .ToList();
        return Task.FromResult(result);
    }
}
