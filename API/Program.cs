using API.BackgroundServices;
using Infrastructure;
using Shared.Results;
using Microsoft.Extensions.FileProviders;
using Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using Domain.Entities;
using Application.DTOs.Identites.Payment;
using Application.Interfaces;
using Application.Services;

var builder = WebApplication.CreateBuilder(args);
// FE
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Đăng ký services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new DateTimeConverter());
    });
builder.Services.Configure<EpayOptions>(builder.Configuration.GetSection("Epay"));

// Gọi DependencyInjection của Infrastructure (đã có DbContext + Services bên trong)
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<BoothMonitorWorker>();
builder.Services.AddHttpClient<IEPAYClientService, EPAYClientService>(c =>
{
    c.Timeout = TimeSpan.FromSeconds(30);
})
.ConfigurePrimaryHttpMessageHandler(() =>
{
    var handler = new HttpClientHandler();
    if (builder.Environment.IsDevelopment())
    {
        handler.ServerCertificateCustomValidationCallback =
            (msg, cert, chain, errors) => true;
    }
    return handler;
});

var app = builder.Build();
var imagesPath = Path.Combine(builder.Environment.ContentRootPath, "Images");

app.UseCors("AllowFrontend");

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(imagesPath),
    RequestPath = "/images"
});

var framePath = Path.Combine(builder.Environment.ContentRootPath, "Frame");
app.UseCors("AllowFrontEnd");
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(framePath),
    RequestPath = "/frame"
});


// Middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowFrontend");
app.UseHttpsRedirection();
app.MapControllers();

app.Run();