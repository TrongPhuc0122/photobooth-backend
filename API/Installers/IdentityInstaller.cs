using Application.Services.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Shared.Constants;

namespace API.Installers
{
    // Chỉ cấu hình xác thực JWT và policy phân quyền.
    // Identity và các dịch vụ liên quan đăng ký tại Infrastructure/IdentityDependencyInjection.cs
    public class IdentityInstaller : IInstaller
    {
        public void InstallServices(IServiceCollection services, IConfiguration configuration)
        {
            //Adding Authentication
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
            })
                .AddJwtBearer(options =>
                {
                    options.SaveToken = true;
                    options.RequireHttpsMetadata = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ClockSkew = TimeSpan.Zero,

                        ValidIssuer = configuration["JWT:ValidIssuer"],
                        ValidAudience = configuration["JWT:ValidAudience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JWT:Secret"]!)),
                    };
                });

            services.AddAuthorization(options =>
            {
                // Mặc định MỌI endpoint đều cần đăng nhập; endpoint công khai phải ghi rõ [AllowAnonymous]
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();

                #region Account (ten policy cu, giu de khong vo code dang dung)
                options.AddPolicy("ReadAccount", policy =>
                    policy.Requirements.Add(new PermissionRequirement(Permissions.UserRead)));

                options.AddPolicy("WriteAccount", policy =>
                    policy.Requirements.Add(new PermissionRequirement(Permissions.UserWrite)));

                options.AddPolicy("DeleteAccount", policy =>
                    policy.Requirements.Add(new PermissionRequirement(Permissions.UserDelete)));
                #endregion

                // Moi quyen trong danh muc la 1 policy cung ten, vd [Authorize(Policy = Permissions.BoothRead)]
                foreach (var (_, name, _, _) in Permissions.All)
                {
                    var allowBooth = Permissions.BoothAllowed.Contains(name);
                    options.AddPolicy(name, policy =>
                        policy.Requirements.Add(new PermissionRequirement(name, allowBooth)));
                }
            });
        }
    }
}