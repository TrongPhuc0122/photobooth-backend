using API.Security;
using Application.DTOs.Commons;
using Application.DTOs.Identites;
using Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Shared.Constants;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class VouchersController : BaseController
    {
        private readonly IVoucherService _voucherService;
        public VouchersController(IVoucherService voucherService)
        {
            _voucherService = voucherService;
        }
        [Authorize(Policy = Permissions.VoucherRead)]
        [HttpGet]
        public IActionResult GetAll([FromQuery] VoucherQueryParameters parameters)
        {
            var result = _voucherService.GetAll(parameters);
            return ToActionResult(result);
        }

        // Tra theo id (khoa chinh): GET api/Vouchers/{voucherId}
        // Tra theo ma voucher (chi chu so): GET api/Vouchers/code/{voucherCode}
        // Ma voucher cung la so nen phai co tien to "code/", neu khong 2 route trung nhau.
        [Authorize(Policy = Permissions.VoucherRead)]
        [HttpGet("{voucherId:int}")]
        public IActionResult GetById([FromRoute] int voucherId)
        {
            var result = _voucherService.GetById(voucherId);
            return ToActionResult(result);
        }
        [Authorize(AuthenticationSchemes = BoothAuthDefaults.BoothOrUser, Policy = Permissions.VoucherRead)]
        [HttpGet("code/{voucherCode:" + VoucherCodeFormat.RouteConstraint + "}")]
        public IActionResult GetVoucherCode([FromRoute] string voucherCode)
        {
            var result = _voucherService.GetVoucherCode(voucherCode);
            return ToActionResult(result);
        }
        [Authorize(Policy = Permissions.VoucherWrite)]
        [HttpPost]
        public async Task<IActionResult> Creater([FromBody] CreateVoucherDto model)
        {
            var result = await _voucherService.CreateAsync(model);
            return ToActionResult(result);
        }
        [Authorize(Policy = Permissions.VoucherWrite)]
        [HttpPut("{voucherId:int}")]
        public async Task<IActionResult> Update([FromRoute] int voucherId, [FromBody] CreateVoucherDto model)
        {
            var result = await _voucherService.UpdateAsync(voucherId, model);
            return ToActionResult(result);
        }
        [Authorize(Policy = Permissions.VoucherDelete)]
        [HttpDelete("{voucherId:int}")]
        public async Task<IActionResult> Delete([FromRoute] int voucherId)
        {
            var result = await _voucherService.SoftDelete(voucherId);
            return ToActionResult(result);
        }
    }
}