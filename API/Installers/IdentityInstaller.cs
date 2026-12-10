using Application.Services.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Text;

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

                #region Account
                options.AddPolicy("ReadAccount", policy =>
                    policy.Requirements.Add(new PermissionRequirement("user.read")));

                options.AddPolicy("WriteAccount", policy =>
                    policy.Requirements.Add(new PermissionRequirement("user.write")));

                options.AddPolicy("DeleteAccount", policy =>
                    policy.Requirements.Add(new PermissionRequirement("user.delete")));
                #endregion
            });
        }
    }
}