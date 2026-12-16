using System.Security.Claims;
using KMLabs.ZakaInsights.Agents.Options;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Api.Auth;
using KMLabs.ZakaInsights.DTOs.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class FinancialChatProviderConfigurationTests
{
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
        Assert.That(context.HasSucceeded, Is.EqualTo(allowed));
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
        var empty = new FinancialChatProviderCatalog(Options.Create(host));
        Assert.That(empty.Host.Model, Is.EqualTo("existing-host-model"));
        Assert.That(empty.GetModels(), Is.Empty);

        host.OpenAI.ApiKey = "synthetic-key-for-test";
        var catalog = new FinancialChatProviderCatalog(Options.Create(host));
        Assert.Multiple(() =>
        {
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("OpenAI", "gpt-6.2-sol", "medium")), Is.True);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("OpenAI", "gpt-6.2-sol", null)), Is.True);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("OpenAI", "gpt-6.2-sol", "unsupported")), Is.False);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("OpenAI", "arbitrary-model", null)), Is.False);
            Assert.That(catalog.IsSupported(new FinancialChatProviderChoice("AzureOpenAI", "unconfigured", null)), Is.False);
        });

        host.OpenAI.BaseUrl = "https://unverified.example";
        Assert.That(catalog.GetModels(), Is.Empty);
    }
}
