using API.Security;
using Microsoft.AspNetCore.RateLimiting;
using Application.DTOs.Identity;
using Application.Interfaces.Services.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace API.Controllers
{
    [ApiController]
    public class AuthController : BaseController
    {
        private readonly IAuthenticationService _authService;

        public AuthController(IAuthenticationService authService)
        {
            _authService = authService;
        }

        [AllowAnonymous]
        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginDto request)
        {
            var result = await _authService.LoginAsync(request);
            return ToActionResult(result);
        }

        [AllowAnonymous]
        [HttpPost("Login2FA")]
        public async Task<IActionResult> LoginWithOTP([FromBody] LoginOtpDto loginOtp)
        {
            var result = await _authService.Login2FaAsync(loginOtp);
            return ToActionResult(result);
        }

        [AllowAnonymous]
        [HttpPost("ResendLoginOtp/{userName}")]
        public async Task<IActionResult> ResendLoginOtp(string userName)
        {
            var result = await _authService.ResendLoginOTPAsync(userName);
            return ToActionResult(result);
        }

        // Chi dung de tao tai khoan DAU TIEN (tu dong la Admin). Khi DB da co user, service tra 403;
        // tai khoan moi phai tao qua POST /api/Accounts (policy WriteAccount).
        [AllowAnonymous]
        [HttpPost("Register")]
        public async Task<IActionResult> Register([FromBody] CreateAccountDto request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var result = await _authService.RegisterAsync(request);
            return ToActionResult(result);
        }

        [HttpPut("ChangePassword")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto request)
        {
            var result = await _authService.ChangePasswordAsync(request, User.Identity!.Name!);
            return ToActionResult(result);
        }

        [AllowAnonymous]
        [HttpPost("Refresh")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenDto request)
        {
            var result = await _authService.RefreshTokenAsync(request);
            return ToActionResult(result);
        }

        [HttpPost("SendEmailConfirmationLink/{email}")]
        [Authorize]
        public async Task<IActionResult> SendEmailConfirmationLink(string email)
        {
            var result = await _authService.SendEmailConfirmationLinkAsync(User.Identity!.Name!, email);
            return ToActionResult(result);
        }

        [HttpPut("ConfirmEmail")]
        [Authorize]
        public async Task<IActionResult> ConfirmEmail([FromBody] EmailToken emailToken)
        {
            var result = await _authService.ConfirmEmailAsync(User.Identity!.Name!, emailToken);
            return ToActionResult(result);
        }

        [HttpGet("Me")]
        [Authorize]
        public async Task<IActionResult> GetCurrentUser()
        {
            var result = await _authService.GetCurrentUserAsync(User.Identity!.Name!);
            return ToActionResult(result);
        }

        [HttpPut("UpdateProfile")]
        [Authorize]
        public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto request)
        {
            var result = await _authService.UpdateProfileAsync(User.Identity!.Name!, request);
            return ToActionResult(result);
        }

        [AllowAnonymous]
        [EnableRateLimiting(AuthRateLimit.PasswordReset)]
        [HttpPost("ForgotPasswordByEmail/{email}")]
        public async Task<IActionResult> ForgotPasswordByEmail(string email)
        {
            var result = await _authService.ForgotPasswordByEmailAsync(email);
            return ToActionResult(result);
        }

        // Nguoi quen mat khau chua dang nhap: token reset (gui qua email) da du xac thuc.
        // Rate limit theo IP de chan do token.
        [AllowAnonymous]
        [EnableRateLimiting(AuthRateLimit.PasswordReset)]
        [HttpPost("ResetPassword")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto resetPassword)
        {
            var result = await _authService.ResetPasswordAsync(resetPassword);
            return ToActionResult(result);
        }
    }
}
