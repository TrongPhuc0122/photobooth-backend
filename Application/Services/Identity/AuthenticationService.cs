using Application.DTOs.Identity;
using Application.DTOs.Notification;
using Application.Interfaces.Commons;
using Application.Interfaces.Services.Identity;
using Application.Interfaces.Services.Notification;
using AutoMapper;
using Domain.Entities.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Shared.Constants;
using Shared.Results;

namespace Application.Services.Identity
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IGenericRepository<RefreshToken, int> _refreshTokenRepository;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly INotificationService _notificationService;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IConfiguration _configuration;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public AuthenticationService(SignInManager<ApplicationUser> signInManager,
            IGenericRepository<RefreshToken, int> refreshTokenRepository,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            INotificationService notificationService,
            IJwtTokenService jwtTokenService,
            IConfiguration configuration,
            IUnitOfWork unitOfWork, IMapper mapper)
        {
            _refreshTokenRepository = refreshTokenRepository;
            _notificationService = notificationService;
            _jwtTokenService = jwtTokenService;
            _signInManager = signInManager;
            _configuration = configuration;
            _userManager = userManager;
            _roleManager = roleManager;
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<ServiceResult<AccountDto>> GetCurrentUserAsync(string userName)
        {
            var user = await _userManager.FindByNameAsync(userName);
            if (user == null) return ServiceResult<AccountDto>.Error(ErrorMessages.UserNotFound);
            var accountDto = _mapper.Map<AccountDto>(user);

            // Mapping bo qua Roles: tu dien vai tro de FE an/hien giao dien theo quyen
            var roleNames = await _userManager.GetRolesAsync(user);
            accountDto.Roles = _roleManager.Roles
                .Where(r => r.Name != null && roleNames.Contains(r.Name))
                .Select(r => new RoleDto { Id = r.Id, Name = r.Name!, Description = r.Description })
                .ToList();

            return ServiceResult<AccountDto>.Success(accountDto);
        }

        public async Task<ServiceResult<AccountDto>> RegisterAsync(CreateAccountDto createAccountDto)
        {
            // Endpoint cong khai chi duoc dung de tao tai khoan dau tien (bootstrap Admin).
            // Khi da co user, tai khoan moi phai tao qua AccountsController (policy WriteAccount).
            if (_userManager.Users.Any())
                return ServiceResult<AccountDto>.Forbidden("Đăng ký công khai đã bị khoá. Liên hệ quản trị viên để được cấp tài khoản.");

            var user = new ApplicationUser
            {
                UserName = createAccountDto.UserName,
                Email = createAccountDto.Email,
                FullName = createAccountDto.FullName,
                CreatedTime = DateTime.UtcNow,
                IsActive = true
            };
            var result = await _userManager.CreateAsync(user, createAccountDto.Password);
            if (!result.Succeeded) return ServiceResult<AccountDto>.Error(string.Join(", ", result.Errors.Select(e => e.Description)));

            // Tai khoan dau tien = Admin (role "Admin" duoc seed trong SeedData)
            var roleResult = await _userManager.AddToRoleAsync(user, "Admin");
            if (!roleResult.Succeeded) return ServiceResult<AccountDto>.Error(string.Join(", ", roleResult.Errors.Select(e => e.Description)));

            var accountDto = _mapper.Map<AccountDto>(user);
            return ServiceResult<AccountDto>.Success(accountDto);
        }

        public async Task<ServiceResult<AuthenticationResult>> LoginAsync(LoginDto loginRequest)
        {
            var user = await _userManager.FindByNameAsync(loginRequest.UserName);
            if (user == null || !user.IsActive)
            {
                return ServiceResult<AuthenticationResult>.Error(ErrorMessages.InvalidCredentials);
            }
            var signInResult = await _signInManager.CheckPasswordSignInAsync(user, loginRequest.Password, false);
            if (!signInResult.Succeeded)
            {
                return ServiceResult<AuthenticationResult>.Error(ErrorMessages.InvalidCredentials);
            }
            if (user.TwoFactorEnabled)
            {
                var code = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);
                var sendEmailResult = SendLoginOtpByEmail(user, code);
                if (!sendEmailResult.IsSuccess)
                {
                    return ServiceResult<AuthenticationResult>.Error("Failed to resend OTP email.");
                }
                return ServiceResult<AuthenticationResult>.Success(new AuthenticationResult()
                {
                    UserName = user.UserName ?? string.Empty,
                    TwoFactorEnabled = true
                });
            }

            var tokens = await GenerateTokenAsync(user, loginRequest.IpAddress);
            return ServiceResult<AuthenticationResult>.Success(new AuthenticationResult()
            {
                AccessToken = tokens.Item1,
                RefreshToken = tokens.Item2,
                UserName = user.UserName ?? string.Empty
            });
        }

        public async Task<ServiceResult<AuthenticationResult>> Login2FaAsync(LoginOtpDto loginRequest)
        {
            var user = await _userManager.FindByNameAsync(loginRequest.UserName);
            if (user == null || !user.IsActive) return ServiceResult<AuthenticationResult>.Error(ErrorMessages.UserNotFound);
            else if (!user.TwoFactorEnabled) return ServiceResult<AuthenticationResult>.Error(ErrorMessages.TwoFactorNotEnabled);
            var validVertification = await _userManager.VerifyTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider, loginRequest.Code);
            if (!validVertification) return ServiceResult<AuthenticationResult>.Error(ErrorMessages.InvalidOTPCode);

            var tokens = await GenerateTokenAsync(user, loginRequest.IpAddress);
            return ServiceResult<AuthenticationResult>.Success(new AuthenticationResult
            {
                AccessToken = tokens.Item1,
                RefreshToken = tokens.Item2,
            });
        }

        public async Task<ServiceResult<AuthenticationResult>> RefreshTokenAsync(RefreshTokenDto request)
        {
            RefreshToken storedRefreshToken;
            try
            {
                storedRefreshToken = _refreshTokenRepository.GetSingleByCondition(rt => rt.Token == request.RefreshToken
                                                 && rt.IsActive
                                                 && rt.ExpiryDate > DateTime.UtcNow, ["User"]);
            }
            catch (KeyNotFoundException)
            {
                // Token sai / het han / da thu hoi => 400 thay vi 500
                return ServiceResult<AuthenticationResult>.Error(ErrorMessages.InvalidRefreshToken);
            }

            var user = storedRefreshToken.User;
            if (user == null || !user.IsActive)
            {
                return ServiceResult<AuthenticationResult>.Error(ErrorMessages.UserNotFound);
            }

            _refreshTokenRepository.Delete(storedRefreshToken);
            var tokens = await GenerateTokenAsync(user, request.IpAddress);

            return ServiceResult<AuthenticationResult>.Success(new AuthenticationResult
            {
                AccessToken = tokens.Item1,
                RefreshToken = tokens.Item2,
            });
        }

        public async Task<ServiceResult> ChangePasswordAsync(ChangePasswordDto changePassword, string userName)
        {
            var user = await _userManager.FindByNameAsync(userName);
            if (user == null) return ServiceResult.Error(ErrorMessages.UserNotFound);

            var isValid = await _userManager.CheckPasswordAsync(user, changePassword.OldPassword);
            if (!isValid) return ServiceResult.Error(ErrorMessages.InvalidPassword);

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var changePasswordResult = await _userManager.ResetPasswordAsync(user, token, changePassword.Password);
            if (!changePasswordResult.Succeeded)
            {
                foreach (var error in changePasswordResult.Errors)
                {
                    return ServiceResult.Error(error.Description);
                }
            }
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> ResendLoginOTPAsync(string userName)
        {
            var user = await _userManager.FindByNameAsync(userName);
            if (user == null) return ServiceResult.Error(ErrorMessages.UserNotFound);
            var code = await _userManager.GenerateTwoFactorTokenAsync(user, TokenOptions.DefaultEmailProvider);
            var sendEmailResult = SendLoginOtpByEmail(user, code);
            if (!sendEmailResult.IsSuccess) return ServiceResult.Error(ErrorMessages.SendEmailFailed);
            return ServiceResult<AuthenticationResult>.Success(new AuthenticationResult()
            {
                UserName = user.UserName ?? string.Empty,
                TwoFactorEnabled = true
            });
        }

        public async Task<ServiceResult> SendEmailConfirmationLinkAsync(string userName, string email)
        {
            var user = await _userManager.FindByNameAsync(userName);
            if (user == null) return ServiceResult.Error(ErrorMessages.UserNotFound);
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var confirmationLink = $"{_configuration["JWT:ValidAudience"]}/{_configuration["EmailConfiguration:ConfirmEmailPath"]}" +
                    $"?token={Uri.EscapeDataString(token)}" +
                    $"&email={Uri.EscapeDataString(email)}";
            var body = $"<p>Hi {user.FullName}</p>" +
                    $"<p>Please confirm your email by clicking in the link below.</p>" +
                    $"<p><a href=\"{confirmationLink}\">Confirm</a></p>" +
                    $"<p>Thank you.</p>";
            var message = new NotificationMessage()
            {
                Email = email,
                Title = "[EMAIL CONFIRMATION LINK]",
                Content = body
            };
            _notificationService.SendAsync(message);
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> ConfirmEmailAsync(string userName, EmailToken emailToken)
        {
            var user = await _userManager.FindByNameAsync(userName);
            if (user == null) return ServiceResult.Error(ErrorMessages.UserNotFound);
            var result = await _userManager.ConfirmEmailAsync(user, emailToken.Token);
            if (result.Succeeded)
            {
                user.Email = emailToken.Email;
                await _userManager.UpdateAsync(user);
                return ServiceResult.Success();
            }
            else
                return ServiceResult.Error(ErrorMessages.InvalidToken);
        }

        public async Task<ServiceResult> UpdateProfileAsync(string userName, UpdateProfileDto profile)
        {
            var user = await _userManager.FindByIdAsync(userName);
            if (user == null) return ServiceResult.Error(ErrorMessages.UserNotFound);
            if (profile.Email != user.Email && user.EmailConfirmed) user.EmailConfirmed = false;
            _mapper.Map(profile, user);
            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
                return ServiceResult<string>.Success("Profile updated successfully");
            return ServiceResult<string>.Error(ErrorMessages.UpdateProfileFailed);
        }

        public async Task<ServiceResult> ForgotPasswordByEmailAsync(string email) 
        {
            var user = await _userManager.FindByEmailAsync(email);
            if (user == null) return ServiceResult.Error(ErrorMessages.UserNotFound);
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var resetLink = $"{_configuration["JWT:ValidAudience"]}/{_configuration["EmailConfiguration:ResetPasswordPath"]}" +
                    $"?token={Uri.EscapeDataString(token)}" +
                    $"&email={Uri.EscapeDataString(email)}";
            var body = $"<p>Hi {user.FullName}</p>" +
                    $"<p>Please reset your password by clicking in the link below.</p>" +
                    $"<p><a href=\"{resetLink}\">Reset Password</a></p>" +
                    $"<p>Thank you.</p>";
            var message = new NotificationMessage()
            {
                Email = email,
                Title = "[PASSWORD RESET LINK]",
                Content = body
            };
            _notificationService.SendAsync(message);
            return ServiceResult.Success();
        }

        public async Task<ServiceResult> ResetPasswordAsync(ResetPasswordDto resetPasswordDto)
        {
            // Endpoint an danh: username sai va token sai tra cung 1 loi, khong lo tai khoan nao ton tai
            var user = await _userManager.FindByNameAsync(resetPasswordDto.UserName);
            const string invalidToken = "Token đặt lại mật khẩu không hợp lệ hoặc đã hết hạn";
            if (user == null) return ServiceResult.Error(invalidToken);
            var result = await _userManager.ResetPasswordAsync(user, resetPasswordDto.Token, resetPasswordDto.Password);
            if (!result.Succeeded)
            {
                if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken)))
                    return ServiceResult.Error(invalidToken);
                foreach (var error in result.Errors)
                {
                    return ServiceResult.Error(error.Description);
                }
            }
            return ServiceResult.Success();
        }
        
        
        #region Private Methods
        private ServiceResult SendLoginOtpByEmail(ApplicationUser user, string code)
        {
            if (!user.EmailConfirmed)
            {
                return ServiceResult.Error(ErrorMessages.EmailNotConfirmed);
            }
            var body = $"<p>Hi {user.FullName}</p>" +
                $"<p>Please login with the OTP below.</p>" +
                $"<p><b>{code}</b></p>";
            var message = new NotificationMessage() { 
                Email = user.Email,
                Title = "[LOGIN OTP CODE]",
                Content = body
            };
            _notificationService.SendAsync(message);
            return ServiceResult.Success();
        }

        private async Task<Tuple<string,string>> GenerateTokenAsync(ApplicationUser user, string createdByIp)
        {
            var accessToken = _jwtTokenService.GenerateAccessToken(user);
            var refreshToken = _jwtTokenService.GenerateRefreshToken();
            var refreshTokenEntity = new RefreshToken
            {
                Token = refreshToken,
                UserId = user.Id,
                ExpiryDate = DateTime.UtcNow.AddDays(Convert.ToDouble(_configuration["JWT:RefreshTokenValidity"])),
                IsActive = true,
                CreatedDate = DateTime.UtcNow,
                CreatedByIp = createdByIp
            };
            _jwtTokenService.RevokeExpireRefreshToken(user.Id);
            _refreshTokenRepository.Add(refreshTokenEntity);
            await _unitOfWork.SaveChangesAsync();
            return new Tuple<string, string>(accessToken, refreshToken);
        }
        #endregion
    }
}

