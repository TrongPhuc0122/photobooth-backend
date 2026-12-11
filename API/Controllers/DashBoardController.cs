using Microsoft.AspNetCore.Authorization;
using Shared.Constants;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Shared;
using Shared.Results;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DashBoardController : BaseController
    {
        private readonly IDashBoardService _dashboardService;
        public DashBoardController(IDashBoardService dashBoardService)
        {
            _dashboardService = dashBoardService;
        }

        [Authorize(Policy = Permissions.DashboardRead)]
        [HttpGet("today")]
        public async Task<IActionResult> GetToday()
        {
            var result = await _dashboardService.GetTodaySummary();
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.DashboardRead)]
        [HttpGet("line-chart")]
        public async Task<IActionResult> GetLineChart(
            [FromQuery] DateTime? From, [FromQuery] DateTime? To,
            [FromQuery] DashBoardQuery range = DashBoardQuery.Last7Days,
            [FromQuery] DashBoardGranularity granularity = DashBoardGranularity.Auto)
        {
            switch (range)
            {
                case DashBoardQuery.Custom:
                    if (!TryGetCustomRange(From, To, out var from, out var to, out var error))
                        return BadRequest(error);
                    return ToActionResult(await _dashboardService.GetDashboard(from, to, granularity));
                // Last7Days, Last6Months không chọn granularity: giữ dạng dữ liệu cũ cho frontend hiện tại
                case DashBoardQuery.Last7Days when granularity == DashBoardGranularity.Auto:
                    return ToActionResult(await _dashboardService.Get7DaysDashboard());
                case DashBoardQuery.Last6Months when granularity == DashBoardGranularity.Auto:
                    return ToActionResult(await _dashboardService.Get6MonthsDashboard());
                default:
                    return ToActionResult(await _dashboardService.GetRevenueByPreset(range, granularity));
            }
        }

        [Authorize(Policy = Permissions.DashboardRead)]
        [HttpGet("bar-chart")]
        public async Task<IActionResult> GetBarChart(
            [FromQuery] DateTime? From, [FromQuery] DateTime? To,
            [FromQuery] DashBoardQuery range = DashBoardQuery.Last7Days)
        {
            switch (range)
            {
                case DashBoardQuery.Custom:
                    if (!TryGetCustomRange(From, To, out var from, out var to, out var error))
                        return BadRequest(error);
                    return ToActionResult(await _dashboardService.GetTopBoothsInCustom(from, to));
                default:
                    return ToActionResult(await _dashboardService.GetTopBoothsByPreset(range));
            }
        }

        [Authorize(Policy = Permissions.DashboardRead)]
        [HttpGet("pie-chart")]
        public async Task<IActionResult> GetPieChart(
            [FromQuery] DateTime? From, [FromQuery] DateTime? To,
            [FromQuery] DashBoardQuery range = DashBoardQuery.Last7Days)
        {
            switch (range)
            {
                case DashBoardQuery.Custom:
                    if (!TryGetCustomRange(From, To, out var from, out var to, out var error))
                        return BadRequest(error);
                    return ToActionResult(await _dashboardService.GetPaymentMethodInCustom(from, to));
                default:
                    return ToActionResult(await _dashboardService.GetPaymentMethodByPreset(range));
            }
        }

        // range=Custom: bắt buộc có From, To và From <= To (thiếu thì trả 400 thay vì crash 500)
        private static bool TryGetCustomRange(DateTime? from, DateTime? to,
            out DateTime fromValue, out DateTime toValue, out string error)
        {
            fromValue = default;
            toValue = default;
            error = string.Empty;
            if (from is null || to is null)
            {
                error = "From và To là bắt buộc khi range=Custom";
                return false;
            }
            if (from.Value > to.Value)
            {
                error = "From phải nhỏ hơn hoặc bằng To";
                return false;
            }
            fromValue = from.Value;
            toValue = to.Value;
            return true;
        }
    }
}
