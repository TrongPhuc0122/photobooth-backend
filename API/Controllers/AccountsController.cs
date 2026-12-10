using Application.DTOs.Commons;
using Application.DTOs.Identity;
using Application.Interfaces.Services.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    public class AccountsController : BaseController
    {
        private readonly IAccountService _accountService;

        public AccountsController(IAccountService accountService)
        {
            _accountService = accountService;
        }
        
        [HttpPost]
        [Authorize(Policy = "WriteAccount")]
        public async Task<IActionResult> Create([FromBody] CreateAccountDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _accountService.CreateAsync(dto);
            return ToActionResult(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Policy = "DeleteAccount")]
        public async Task<IActionResult> Delete(string id)
        {
            var result = await _accountService.Delete(id);
            return ToActionResult(result);
        }

        [HttpGet]
        [Authorize(Policy = "ReadAccount")]
        public async Task<IActionResult> GetListAsync([FromQuery] CommonQueryParameters parameters)
        {
            var result = await _accountService.GetListAsync(parameters);
            return ToActionResult(result);
        }
    }
}
