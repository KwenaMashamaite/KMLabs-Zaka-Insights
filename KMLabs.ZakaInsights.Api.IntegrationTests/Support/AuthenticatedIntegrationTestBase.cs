using System.Net.Http.Headers;
using System.Net.Http.Json;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.DTOs.Auth;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Support;

internal abstract class AuthenticatedIntegrationTestBase
{
    protected const string TestEmail = "integration.user@example.com";
    protected const string TestPassword = "SecurePass123!";
    protected TestApplicationFactory Factory { get; private set; } = null!;
    protected HttpClient Client { get; private set; } = null!;
    protected string AccessToken { get; private set; } = string.Empty;

    [OneTimeSetUp]
    public void CreateApplication()
    {
        Factory = new TestApplicationFactory();
        Client = Factory.CreateClient();
    }

    [SetUp]
    public async Task ResetApplicationState()
    {
        await Factory.ResetDatabaseAsync();
        AccessToken = await RegisterVerifiedUserAsync();
    }

    [OneTimeTearDown]
    public void DisposeApplication()
    {
        Client.Dispose();
        Factory.Dispose();
    }

    protected HttpRequestMessage AuthorizedRequest<T>(
        HttpMethod method,
        string path,
        T? body = default)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    protected HttpRequestMessage AuthorizedRequest(HttpMethod method, string path) =>
        AuthorizedRequest<object>(method, path);

    protected static async Task<ApiResponse<T>> ReadAsync<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<ApiResponse<T>>()
        ?? throw new AssertionException("The API response body was empty.");

    private async Task<string> RegisterVerifiedUserAsync()
    {
        var registerResponse = await Client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest
            {
                Name = "Integration",
                Surname = "User",
                Email = TestEmail,
                Password = TestPassword
            });
        Assert.That(registerResponse.IsSuccessStatusCode, Is.True);

        var verifyResponse = await Client.PostAsJsonAsync(
            "/api/auth/verify-email",
            new VerifyEmailRequest
            {
                Email = TestEmail,
                Code = DeterministicVerificationCodeService.Code
            });
        Assert.That(verifyResponse.IsSuccessStatusCode, Is.True);

        return (await ReadAsync<AuthTokenResponse>(verifyResponse)).Data!.AccessToken;
    }
}
