using System.Security.Claims;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Clients;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class FinancialChatProviderConfigurationTests
{
    private static FinancialChatProviderCatalog Catalog(AgentOptions host) =>
        new(Microsoft.Extensions.Options.Options.Create(host), new AgentProviderRegistry([
            new OpenAiAgentProvider(Microsoft.Extensions.Options.Options.Create(host.OpenAI)),
            new AzureOpenAiAgentProvider(Microsoft.Extensions.Options.Options.Create(host.AzureOpenAI))
        ]));

    [TestCase("approved-account", "session", true)]
    [TestCase("approved-account", "personal_access_token", false)]
    [TestCase("approved-account", "integration_api_key", false)]
    [TestCase("ordinary-account", "session", false)]
    public async Task OnlyProvisionedSessionsHaveSuperAdminAccess(string id, string credential, bool allowed)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authorization:SuperAdminUserIds:0"] = "approved-account"
        }).Build();
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, id), new Claim("credential_type", credential)], "test"));
        var requirement = new SuperAdminSessionRequirement();
        var context = new AuthorizationHandlerContext([requirement], user, null);
        await new SuperAdminSessionAuthorizationHandler(config).HandleAsync(context);
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = user } };
        var currentUser = new HttpContextCurrentUserContext(accessor, config);
        Assert.Multiple(() =>
        {
            Assert.That(context.HasSucceeded, Is.EqualTo(allowed));
            Assert.That(currentUser.IsSuperAdminSession, Is.EqualTo(allowed));
        });
    }

    [Test]
    public void IsSuperAdminSession_WithinDelegatedExecutionOrWithoutHttpRequest_DeniesAuthority()
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authorization:SuperAdminUserIds:0"] = "approved-account"
        }).Build();
        var user = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "approved-account"), new Claim("credential_type", "session")], "test"));
        var accessor = new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = user } };
        try
        {
            var currentUser = new HttpContextCurrentUserContext(accessor, config);
            Assert.That(currentUser.IsSuperAdminSession, Is.True);
            using (currentUser.BeginScope("approved-account"))
            {
                Assert.That(currentUser.IsSuperAdminSession, Is.False);
            }

            Assert.That(currentUser.IsSuperAdminSession, Is.True);
            accessor.HttpContext = null;
            Assert.That(currentUser.IsSuperAdminSession, Is.False);
        }
        finally
        {
            accessor.HttpContext = null;
        }
    }

    [Test]
    public async Task AHostWithoutProvisionedAccountsHasNoSuperAdmin()
    {
        var auth = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, "any-account"), new Claim("credential_type", "session")], "test"));
        var requirement = new SuperAdminSessionRequirement();
        var context = new AuthorizationHandlerContext([requirement], auth, null);
        await new SuperAdminSessionAuthorizationHandler(new ConfigurationBuilder().Build()).HandleAsync(context);
        Assert.That(context.HasSucceeded, Is.False);
    }

    [Test]
    public void CatalogPreservesHostAndRejectsUnsupportedProvidersModelsAndEfforts()
    {
        var host = new AgentOptions { Provider = "OpenAI", Model = "existing-host-model" };
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Agent:ProviderCatalog:Providers:0:Key"] = "OpenAI",
            ["Agent:ProviderCatalog:Providers:0:Models:0:Key"] = "new-preset",
            ["Agent:ProviderCatalog:Providers:0:Models:0:ModelId"] = "configured-model-id",
            ["Agent:ProviderCatalog:Providers:0:Models:0:Name"] = "Configured model",
            ["Agent:ProviderCatalog:Providers:0:Models:0:ReasoningEfforts:0:Key"] = "medium",
            ["Agent:ProviderCatalog:Providers:1:Key"] = "AzureOpenAI",
            ["Agent:ProviderCatalog:Providers:1:Models:0:Key"] = "azure-model",
            ["Agent:ProviderCatalog:Providers:1:Models:0:ModelId"] = "deployment-01"
        }).Build().GetSection("Agent:ProviderCatalog").Bind(host.ProviderCatalog);
        var empty = Catalog(host);
        Assert.That(empty.Host.Model, Is.EqualTo("existing-host-model"));
        Assert.That(empty.GetModels(), Is.Empty);

        host.OpenAI.ApiKey = "synthetic-key-for-test";
        var catalog = Catalog(host);
        Assert.Multiple(() =>
        {
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("OpenAI", "configured-model-id", "medium")), Is.True);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("OpenAI", "configured-model-id", null)), Is.True);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("OpenAI", "configured-model-id", "unsupported")), Is.False);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("OpenAI", "arbitrary-model", null)), Is.False);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("AzureOpenAI", "unconfigured", null)), Is.False);
        });

        host.OpenAI.BaseUrl = "https://unverified.example";
        Assert.That(catalog.GetModels(), Is.Empty);

        host.AzureOpenAI.ApiKey = "synthetic-key-for-test";
        host.AzureOpenAI.Endpoint = "https://example.openai.azure.com";
        host.AzureOpenAI.InteractiveHostedDeployment = "legacy-deployment";
        Assert.Multiple(() =>
        {
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("AzureOpenAI", "deployment-01", null)), Is.True);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("AzureOpenAI", "legacy-deployment", null)), Is.True);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("AzureOpenAI", "deployment-01", "medium")), Is.False);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("OpenAI", "configured-model-id", null)), Is.False);
        });
    }
}
