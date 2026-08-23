using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.DTOs.Auth;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

internal sealed class PersonalAccessTokensControllerIntegrationTests : AuthenticatedIntegrationTestBase
{
    private const string IntegrationApiKey =
        "kmlabs_test_b523426d9fe89229f9e6cc72549a244a5c096d39c1f2411d07bdaadd6caaeb8d";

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

    [Test]
    public async Task Validate_WithSessionButWithoutIntegrationApiKey_ReturnsUnauthorized()
    {
        var issued = await CreateTokenAsync(new CreatePersonalAccessTokenRequest(
            "Budgets reader", true, false, false, false, false, false,
            DateTime.UtcNow.AddDays(30)));
        using var request = AuthorizedRequest(
            HttpMethod.Post,
            "/api/personal-access-tokens/validate",
            new ValidatePersonalAccessTokenRequest(
                issued.Secret,
                [PersonalAccessTokenPermission.BudgetsRead]));

        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Validate_WithInvalidIntegrationApiKey_ReturnsUnauthorized()
    {
        using var request = IntegrationRequest(new ValidatePersonalAccessTokenRequest(
            "zaka_pat_unknown",
            [PersonalAccessTokenPermission.BudgetsRead]));
        request.Headers.Remove("X-KMLabs-Integration-Key");
        request.Headers.Add("X-KMLabs-Integration-Key", "invalid-integration-key");

        using var response = await Client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Validate_WithIntegrationApiKey_ReturnsOwnerAndExactPermissions()
    {
        var issued = await CreateTokenAsync(new CreatePersonalAccessTokenRequest(
            "Budget item writer", false, false, false, true, true, false,
            DateTime.UtcNow.AddDays(30)));
        var expectedUserId = await Factory.QueryDatabaseAsync(async database =>
        {
            var token = await database.PersonalAccessTokens.FindAsync(issued.Token.Id);
            return token!.UserId;
        });
        using var request = IntegrationRequest(new ValidatePersonalAccessTokenRequest(
            issued.Secret,
            [
                PersonalAccessTokenPermission.BudgetItemsRead,
                PersonalAccessTokenPermission.BudgetItemsWrite
            ]));

        using var response = await Client.SendAsync(request);
        var validation = (await ReadAsync<PersonalAccessTokenValidation>(response)).Data!;

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(validation.IsValid, Is.True);
            Assert.That(validation.HasRequiredPermissions, Is.True);
            Assert.That(validation.UserId, Is.EqualTo(expectedUserId));
            Assert.That(validation.CanReadBudgets, Is.False);
            Assert.That(validation.CanWriteBudgets, Is.False);
            Assert.That(validation.CanReadBudgetProposal, Is.False);
            Assert.That(validation.CanReadBudgetItems, Is.True);
            Assert.That(validation.CanWriteBudgetItems, Is.True);
            Assert.That(validation.CanReadBudgetItemTransactions, Is.False);
            Assert.That(validation.MissingPermissions, Is.Empty);
        });
    }

    [Test]
    public async Task Validate_WhenRequiredPermissionIsNotGranted_ReturnsMissingPermission()
    {
        var issued = await CreateTokenAsync(new CreatePersonalAccessTokenRequest(
            "Budgets reader", true, false, false, false, false, false,
            DateTime.UtcNow.AddDays(30)));
        using var request = IntegrationRequest(new ValidatePersonalAccessTokenRequest(
            issued.Secret,
            [
                PersonalAccessTokenPermission.BudgetsRead,
                PersonalAccessTokenPermission.BudgetsWrite
            ]));

        using var response = await Client.SendAsync(request);
        var validation = (await ReadAsync<PersonalAccessTokenValidation>(response)).Data!;

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(validation.IsValid, Is.True);
            Assert.That(validation.HasRequiredPermissions, Is.False);
            Assert.That(validation.CanReadBudgets, Is.True);
            Assert.That(validation.CanWriteBudgets, Is.False);
            Assert.That(
                validation.MissingPermissions,
                Is.EqualTo(new[] { PersonalAccessTokenPermission.BudgetsWrite }));
        });
    }

    [Test]
    public async Task Validate_WithIntegrationApiKeyAndUnknownToken_ReturnsInvalidResult()
    {
        using var request = IntegrationRequest(new ValidatePersonalAccessTokenRequest(
            "zaka_pat_unknown",
            [PersonalAccessTokenPermission.BudgetsRead]));

        using var response = await Client.SendAsync(request);
        var validation = (await ReadAsync<PersonalAccessTokenValidation>(response)).Data!;

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(validation.IsValid, Is.False);
            Assert.That(validation.HasRequiredPermissions, Is.False);
            Assert.That(validation.UserId, Is.Null);
            Assert.That(validation.CanReadBudgets, Is.False);
            Assert.That(validation.CanWriteBudgets, Is.False);
            Assert.That(validation.CanReadBudgetProposal, Is.False);
            Assert.That(validation.CanReadBudgetItems, Is.False);
            Assert.That(validation.CanWriteBudgetItems, Is.False);
            Assert.That(validation.CanReadBudgetItemTransactions, Is.False);
            Assert.That(
                validation.MissingPermissions,
                Is.EqualTo(new[] { PersonalAccessTokenPermission.BudgetsRead }));
        });
    }

    [Test]
    public async Task Validate_WithoutRequiredPermissions_ReturnsBadRequest()
    {
        using var request = IntegrationRequest(new ValidatePersonalAccessTokenRequest(
            "zaka_pat_unknown",
            []));

        using var response = await Client.SendAsync(request);
        var result = await ReadAsync<object>(response);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(
                result.Message,
                Is.EqualTo("Specify at least one required budget permission."));
        });
    }

    [Test]
    public async Task Validate_WithUnsupportedPermission_ReturnsBadRequest()
    {
        using var request = IntegrationRequest(new ValidatePersonalAccessTokenRequest(
            "zaka_pat_unknown",
            [(PersonalAccessTokenPermission)999]));

        using var response = await Client.SendAsync(request);
        var result = await ReadAsync<object>(response);

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(
                result.Message,
                Is.EqualTo(
                    "Unsupported personal access token permission: 999."));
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

    private static HttpRequestMessage IntegrationRequest(
        ValidatePersonalAccessTokenRequest validationRequest)
    {
        var request = new HttpRequestMessage(
            HttpMethod.Post,
            "/api/personal-access-tokens/validate");
        request.Headers.Add("X-KMLabs-Integration-Key", IntegrationApiKey);
        request.Content = JsonContent.Create(validationRequest);

        return request;
    }
}
