using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DTOs.Auth;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

internal sealed class PersonalAccessTokensControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    [Test]
    public async Task Create_WithGranularBudgetItemReadPermission_AllowsOnlyMatchingEndpoint()
    {
        var issued = await CreateTokenAsync(new CreatePersonalAccessTokenRequest(
            "Budget items reader", false, false, false, true, false, false,
            DateTime.UtcNow.AddDays(30)));

        using var itemsResponse = await Client.SendAsync(PatRequest(
            HttpMethod.Get, "/api/budgets/items", issued.Secret));
        using var budgetsResponse = await Client.SendAsync(PatRequest(
            HttpMethod.Get, "/api/budgets", issued.Secret));
        using var settingsResponse = await Client.SendAsync(PatRequest(
            HttpMethod.Get, "/api/settings/financial", issued.Secret));

        Assert.Multiple(() =>
        {
            Assert.That(itemsResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(budgetsResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            Assert.That(settingsResponse.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
        });
    }

    [Test]
    public async Task Revoke_WithSession_ReplacesSecretAndInvalidatesPreviousSecret()
    {
        var issued = await CreateTokenAsync(new CreatePersonalAccessTokenRequest(
            "Budgets reader", true, false, false, false, false, false,
            DateTime.UtcNow.AddDays(30)));

        using var rotateRequest = AuthorizedRequest(
            HttpMethod.Post, $"/api/personal-access-tokens/{issued.Token.Id}/revoke", new { });
        using var rotateResponse = await Client.SendAsync(rotateRequest);
        var replacement = (await ReadAsync<IssuedPersonalAccessToken>(rotateResponse)).Data!;
        using var oldResponse = await Client.SendAsync(PatRequest(
            HttpMethod.Get, "/api/budgets", issued.Secret));
        using var newResponse = await Client.SendAsync(PatRequest(
            HttpMethod.Get, "/api/budgets", replacement.Secret));

        Assert.Multiple(() =>
        {
            Assert.That(rotateResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(replacement.Secret, Is.Not.EqualTo(issued.Secret));
            Assert.That(oldResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(newResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        });
    }

    [Test]
    public async Task Delete_WithSession_RemovesTokenAndItsAccess()
    {
        var issued = await CreateTokenAsync(new CreatePersonalAccessTokenRequest(
            "Proposal reader", false, false, true, false, false, false,
            null));

        using var deleteRequest = AuthorizedRequest(
            HttpMethod.Delete, $"/api/personal-access-tokens/{issued.Token.Id}");
        using var deleteResponse = await Client.SendAsync(deleteRequest);
        using var accessResponse = await Client.SendAsync(PatRequest(
            HttpMethod.Get, "/api/budgets/proposal?budgetMonth=2026-07-01", issued.Secret));

        Assert.Multiple(() =>
        {
            Assert.That(deleteResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(accessResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        });
    }

    private async Task<IssuedPersonalAccessToken> CreateTokenAsync(CreatePersonalAccessTokenRequest request)
    {
        using var message = AuthorizedRequest(HttpMethod.Post, "/api/personal-access-tokens", request);
        using var response = await Client.SendAsync(message);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return (await ReadAsync<IssuedPersonalAccessToken>(response)).Data!;
    }

    private static HttpRequestMessage PatRequest(HttpMethod method, string path, string secret)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        return request;
    }
}
