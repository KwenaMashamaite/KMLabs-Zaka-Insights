using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Api.ExceptionHandling;
using KMLabs.ZakaInsights.Api.Extensions;
using KMLabs.ZakaInsights.Application.Extensions;
using Microsoft.AspNetCore.Authentication;
using NLog.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Host.UseNLog();

// Add services
builder.Services.AddApplication(builder.Configuration);
builder.Services.AddApiServices();
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();
builder.Services
    .AddAuthentication(BearerTokenAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, BearerTokenAuthenticationHandler>(
        BearerTokenAuthenticationHandler.SchemeName,
        options => { });
builder.Services.AddAuthorization();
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
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
