using KMLabs.Auditing.DataAccess.Extensions;
using KMLabs.ZakaInsights.Agents.Extensions;
using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.Api.ExceptionHandling;
using KMLabs.ZakaInsights.Api.Extensions;
using KMLabs.ZakaInsights.Application.Extensions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.FeatureManagement;
using Microsoft.OpenApi;
using NLog;
using NLog.Web;
using System.Reflection;

var logger = LogManager
    .Setup()
    .LoadConfigurationFromAppSettings()
    .GetCurrentClassLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Logging.ClearProviders();
    builder.Host.UseNLog();

    // Add services
    builder.Services.AddAgents(builder.Configuration);
    builder.Services.AddAuditing(builder.Configuration);
    builder.Services.AddApplication(builder.Configuration);
    builder.Services.AddBudgetCreationJob(builder.Configuration);
    builder.Services.AddBudgetDocumentDeliveryJob(builder.Configuration);
    builder.Services.AddPaySlipUploadReminderJob(builder.Configuration);
    builder.Services.AddApiServices();
    builder.Services.AddFeatureManagement();
    builder.Services.AddScoped<IFeatureAvailabilityService, FeatureAvailabilityService>();
    builder.Services.AddHttpClient();
    builder.Services.AddHttpContextAccessor();

    builder.Services
        .AddAuthentication(BearerTokenAuthenticationHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, BearerTokenAuthenticationHandler>(
            BearerTokenAuthenticationHandler.SchemeName,
            options => { });

    builder.Services.AddZakaInsightsAuthorization();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();

    builder.Services.AddControllers();
    builder.Services.AddApiResponseOptions();

    // OpenAPI
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(options =>
    {
        var xmlFileName = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlFilePath = Path.Combine(AppContext.BaseDirectory, xmlFileName);
        options.IncludeXmlComments(xmlFilePath);

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Name = "Authorization",
            In = ParameterLocation.Header,
            Description = "Enter: Bearer {token}"
        });

        options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("bearer", document)] = []
        });
    });

    var app = builder.Build();

    if (!app.Environment.IsEnvironment("Testing"))
    {
        await app.Services.ApplyMigrationsAsync();
        await app.Services.ApplyAuditingMigrationsAsync();
    }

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

    await app.RunAsync();
}
catch (Exception exception)
{
    logger.Error(exception, "Application startup failed, Shutting down.");

    Environment.ExitCode = 1;
}
finally
{
    LogManager.Shutdown();
}

/// <summary>
/// Provides the API entry point used by the application host and integration tests.
/// </summary>
public partial class Program;
