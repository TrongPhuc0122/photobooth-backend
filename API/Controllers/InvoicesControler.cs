using Shared.Constants;
using API.Security;
using Application.DTOs.Commons;
using Application.DTOs.Identites;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InvoicesController : BaseController
    {
        private readonly IInvoiceService _invoiceService;

        public InvoicesController(IInvoiceService invoiceService)
        {
            _invoiceService = invoiceService;
        }

        [Authorize(Policy = Permissions.InvoiceRead)]
        [HttpGet]
        public IActionResult GetAll([FromQuery] InvoiceQueryParameters parameters)
        {
            var result = _invoiceService.GetAll(parameters);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.InvoiceRead)]
        [HttpGet("detail")]
        public IActionResult GetDetailAll([FromQuery] InvoiceQueryParameters parameters)
        {
            var result = _invoiceService.GetDetailAll(parameters);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.InvoiceRead)]
        [HttpGet("{invoiceId:int}")]
        public IActionResult GetById([FromRoute] int invoiceId)
        {
            var result = _invoiceService.GetById(invoiceId);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.InvoiceRead)]
        [HttpGet("detail/{invoiceId:int}")]
        public IActionResult GetDetailById([FromRoute] int invoiceId)
        {
            var result = _invoiceService.GetDetailById(invoiceId);
            return ToActionResult(result);
        }

        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPost("{boothId:Guid}")]
        public async Task<IActionResult> Create([FromRoute] Guid boothId, [FromBody] CreateInvoicesDto model)
        {
            if (ForbidOtherBooth(boothId) is { } forbid) return forbid;
            var result = await _invoiceService.CreateInvoice(boothId, model);
            return ToActionResult(result);
        }
    }
}