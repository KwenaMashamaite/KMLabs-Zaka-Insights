using KMLabs.ZakaInsights.Web.Auth;
using KMLabs.ZakaInsights.Web.Components;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Documents.Services;
using KMLabs.ZakaInsights.Web.Features.Accounts.Services;
using KMLabs.ZakaInsights.Web.Features.Insights.Services;
using KMLabs.ZakaInsights.Web.Features.Settings.Services;
using KMLabs.ZakaInsights.Web.Features.FeatureManagement.Services;
using KMLabs.ZakaInsights.Web.Features.Chat.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using ApexCharts;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddMudServices();
builder.Services.AddApexCharts();
builder.Services.AddHealthChecks();
builder.Services.AddCascadingAuthenticationState();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/unauthorized";
        options.SlidingExpiration = false;
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IStatementUploadService, StatementUploadService>();
builder.Services.AddScoped<IThemePreferenceService, ThemePreferenceService>();
builder.Services.AddScoped<IInsightsFilterState, InsightsFilterState>();
builder.Services.AddScoped<IAccountsFilterState, AccountsFilterState>();
builder.Services.AddScoped<ISessionExpiryHandler, SessionExpiryHandler>();
builder.Services.AddScoped<IClientFeatureService, ClientFeatureService>();
builder.Services.AddScoped<ChatConversationService>();
builder.Services.Configure<SessionMonitoringOptions>(
    builder.Configuration.GetSection("SessionMonitoring"));

void ConfigureApiClient(HttpClient client)
{
    var baseUrl = builder.Configuration["ZakaInsightsApi:BaseUrl"];

    if (!string.IsNullOrWhiteSpace(baseUrl))
    {
        client.BaseAddress = new Uri(baseUrl);
    }
}

builder.Services.AddHttpClient("ZakaInsightsApi", ConfigureApiClient);
builder.Services.AddHttpClient<IZakaInsightsClient, ZakaInsightsClient>(ConfigureApiClient);
builder.Services.AddHttpClient<IAgentClient, AgentClient>(ConfigureApiClient);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapWebAuthEndpoints();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
