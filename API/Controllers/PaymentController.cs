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

        [AllowAnonymous] // TODO(SECURITY): endpoint cho booth, thay bang xac thuc booth (API key) truoc khi len production
        [HttpPost("{boothId:guid}")]
        public async Task<IActionResult> PushAmount(Guid boothId, [FromBody] CreatePaymentDto dto)
        {
            // TODO(SECURITY): boothId đang lấy từ URL để test, client tự khai nên GIẢ MẠO được.
            // PHẢI thay bằng boothId từ handshake WS (claim/session) trước khi lên production.
            var result = await _paymentService.CreatePayment(dto, boothId);
            return ToActionResult(result);
        }
        [HttpGet]
        public IActionResult GetAll([FromQuery] PaymentQueryParameters parameters)
        {
            var result = _paymentService.GetAll(parameters);
            return ToActionResult(result);
        }
    }
}