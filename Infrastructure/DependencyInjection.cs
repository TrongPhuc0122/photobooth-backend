using Application.DTOs.Identites;
using Application.Interfaces;
using Application.Interfaces.Commons;
using Application.Services;
using Infrastructure.Context;
using Infrastructure.Context.Factories;
using Infrastructure.Context.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // DbContext
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

            // AutoMapper
            services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());
            // UnitOfWork
            services.AddScoped<IUnitOfWork, UnitOfWork>();

            // Generic repository
            services.AddScoped(typeof(IGenericRepository<,>), typeof(GenericRepository<,>));

            // Services (tables)
            services.AddScoped<IBranchService, BranchService>();
            services.AddScoped<IBoothService, BoothService>();
            services.AddScoped<IInvoiceService, InvoiceService>();
            services.AddScoped<IVoucherService, VoucherService>();
            services.AddScoped<IDashBoardService, DashBoardService>();
            services.AddScoped<IPhotoServices, PhotoService>();
            services.AddScoped<IVideoService, VideoService>();
            services.AddScoped<ISessionService, SessionService>();
            services.AddScoped<IFrameService, FrameService>();
            services.AddScoped<ITopicService, TopicService>();
            services.AddScoped<ISummeryService, SummeryService>();
            services.AddScoped<ISettingService, SettingService>();
            services.AddScoped<IPaymentService, PaymentService>();
            services.AddScoped<IPaymentNotificationService, PaymentNotifyServices>();
            services.AddScoped<IBoothSecretStore, BoothSecretStore>();
            services.AddScoped<Application.Interfaces.Repositories.IVoucherUsageRepository, VoucherUsageRepository>();
            services.AddScoped<Application.Interfaces.Repositories.IPaymentStatusRepository, PaymentStatusRepository>();
            return services;
        }
    }
}
