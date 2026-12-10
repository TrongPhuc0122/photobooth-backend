using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace API.Installers
{
    // Khai báo JWT Bearer trong swagger.json:
    //  - Swagger UI có nút "Authorize": dán token 1 lần, mọi request tự gửi kèm.
    //  - Postman (sync/import từ spec) tự tạo auth Bearer cho collection.
    // Endpoint [AllowAnonymous] được đánh dấu không cần auth.
    public class SwaggerInstaller : IInstaller
    {
        public const string SchemeName = "Bearer";

        public void InstallServices(IServiceCollection services, IConfiguration configuration)
        {
            services.AddSwaggerGen(c =>
            {
                c.AddSecurityDefinition(SchemeName, new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Gọi POST /api/Auth/Login, copy accessToken và dán vào đây (không cần chữ 'Bearer ')."
                });
                c.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference(SchemeName, document)] = new List<string>()
                });
                c.OperationFilter<AllowAnonymousOperationFilter>();
            });
        }
    }

    public class AllowAnonymousOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
            // ASP.NET Core: có [AllowAnonymous] là bỏ qua xác thực, kể cả khi có [Authorize]
            if (metadata.OfType<IAllowAnonymous>().Any())
                operation.Security = new List<OpenApiSecurityRequirement>();
        }
    }
}
