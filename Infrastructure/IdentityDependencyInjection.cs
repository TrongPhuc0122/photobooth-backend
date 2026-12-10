using Application.Interfaces.Commons;
using Application.Interfaces.Queries;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services.Caching;
using Application.Interfaces.Services.Identity;
using Application.Interfaces.Services.Notification;
using Application.Services.Commons;
using Application.Services.Identity;
using Domain.Entities.Identity;
using Infrastructure.Caching;
using Infrastructure.Context;
using Infrastructure.Context.Queries;
using Infrastructure.Context.Repositories;
using Infrastructure.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure
{
    public static class IdentityDependencyInjection
    {
        public static IServiceCollection AddIdentityInfrastructure(this IServiceCollection services)
        {
            services.AddIdentity<ApplicationUser, ApplicationRole>()
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            services.Configure<IdentityOptions>(opts =>
            {
                opts.SignIn.RequireConfirmedEmail = false;
                opts.Password.RequireDigit = true;
                opts.Password.RequireLowercase = true;
                opts.Password.RequireNonAlphanumeric = true;
                opts.Password.RequireUppercase = true;
                opts.Password.RequiredLength = 8;
                opts.Password.RequiredUniqueChars = 0;
            });
            services.Configure<DataProtectionTokenProviderOptions>(opts => opts.TokenLifespan = TimeSpan.FromHours(10));

            services.AddHttpContextAccessor();
            services.AddMemoryCache();

            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddSingleton<ICacheService, MemoryCacheService>();   // Singleton: giữ danh sách khóa cache
            services.AddScoped<INotificationService, NoOpNotificationService>();

            services.AddScoped<IPermissionRepository, PermissionRepository>();
            services.AddScoped<IRoleQuery, RoleQuery>();
            services.AddScoped<IUserQuery, UserQuery>();

            services.AddScoped<IJwtTokenService, JwtTokenService>();
            services.AddScoped<IAuthenticationService, AuthenticationService>();
            services.AddScoped<IAccountService, AccountService>();
            services.AddScoped<IRoleService, RoleService>();
            services.AddScoped<IPermissionService, PermissionService>();

            services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
            return services;
        }
    }
}