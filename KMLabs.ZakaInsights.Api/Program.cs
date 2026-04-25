using KMLabs.ZakaInsights.Api.ExceptionHandling;
using KMLabs.ZakaInsights.Api.Extensions;
using KMLabs.ZakaInsights.Application.Extensions;
using NLog.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Host.UseNLog();

// Add services
builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddApiResponseOptions();

// OpenAPI (you already have this)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await app.Services.ApplyMigrationsAsync();

app.UseExceptionHandler();

//if (app.Environment.IsDevelopment())
{
        app.UseSwagger();
        app.UseSwaggerUI();
}

//app.UseHttpsRedirection();
//app.UseAuthorization();

app.MapControllers();

app.Run();
