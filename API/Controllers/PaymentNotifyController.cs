using Application.DTOs.Identites.Payment;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    // EPAY goi vao: xac thuc bang chu ky RSA trong service, khong dung JWT
    [AllowAnonymous]
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentNotifyController : BaseController
    {
        private readonly IPaymentNotificationService _paymentNotifyService;
        public PaymentNotifyController(IPaymentNotificationService paymentNotificationService)
        {
            _paymentNotifyService = paymentNotificationService;
        }
        [HttpPost]
        public async Task<IActionResult> EPAY([FromBody] CreatePaymentNotifyDto dto)
        {
            var result = await _paymentNotifyService.EPAY_Request(dto);
            return ToActionResult(result);
        }
    }
}