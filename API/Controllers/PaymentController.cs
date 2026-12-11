using Shared.Constants;
using API.Security;
using Application.DTOs.Commons;
using Application.DTOs.Identites.Payment;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentController : BaseController
    {
        private readonly IPaymentService _paymentService;

        public PaymentController(IPaymentService paymentService)
        {
            _paymentService = paymentService;
        }

        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPost("{boothId:guid}")]
        public async Task<IActionResult> PushAmount(Guid boothId, [FromBody] CreatePaymentDto dto)
        {
            // boothId trong URL phai khop booth trong token HMAC
            if (ForbidOtherBooth(boothId) is { } forbid) return forbid;
            var result = await _paymentService.CreatePayment(dto, boothId);
            return ToActionResult(result);
        }

        // Booth huỷ giao dịch khi khách bỏ thanh toán: huỷ mapping VA bên EPAY (pcode 9002)
        [Authorize(AuthenticationSchemes = BoothAuthDefaults.Scheme)]
        [HttpPost("{boothId:guid}/{paymentId:int}/cancel")]
        public async Task<IActionResult> Cancel(Guid boothId, int paymentId)
        {
            if (ForbidOtherBooth(boothId) is { } forbid) return forbid;
            var result = await _paymentService.CancelPayment(paymentId, boothId);
            return ToActionResult(result);
        }

        [Authorize(Policy = Permissions.PaymentRead)]
        [HttpGet]
        public IActionResult GetAll([FromQuery] PaymentQueryParameters parameters)
        {
            var result = _paymentService.GetAll(parameters);
            return ToActionResult(result);
        }
    }
}