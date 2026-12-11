using Microsoft.AspNetCore.Authorization;
using Shared.Constants;
using Application.DTOs.Identites;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers;
[ApiController]
[Route("api/[controller]")]
public class SummeryController : BaseController
{
    private readonly ISummeryService _summeryService;

    public SummeryController(ISummeryService summeryService)
    {
        _summeryService = summeryService;
    }

    [Authorize(Policy = Permissions.DashboardRead)]
    [HttpGet]
    public IActionResult GetSummeryInfor()
    {
        var result = _summeryService.GetSummeryInfor();
        return ToActionResult(result);
    }
}