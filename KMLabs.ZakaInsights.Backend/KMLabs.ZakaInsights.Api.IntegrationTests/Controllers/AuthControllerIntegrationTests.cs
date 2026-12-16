using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using KMLabs.ZakaInsights.Api.IntegrationTests.Support;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Auth;
using KMLabs.ZakaInsights.DTOs.Features;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

[TestFixture]
[NonParallelizable]
internal sealed class AuthControllerIntegrationTests
{
    private const string Email = "jane.doe@example.com";
    private const string Password = "SecurePass123!";
    private TestApplicationFactory _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        _factory = new TestApplicationFactory();
        _client = _factory.CreateClient();
    }

    [SetUp]
    public Task SetUp() => _factory.ResetDatabaseAsync();

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task Register_WithValidRequest_PersistsAccountAndReturnsContract()
    {
        var response = await RegisterAsync();

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<object>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.True);
            Assert.That(body.Message, Is.EqualTo("Account created. Check your email for the verification code."));
            Assert.That(body.Data, Is.Null);
        });

        var user = await SingleUserAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.Name, Is.EqualTo("Jane"));
            Assert.That(user.Surname, Is.EqualTo("Doe"));
            Assert.That(user.Email, Is.EqualTo(Email));
            Assert.That(user.NormalizedEmail, Is.EqualTo(Email.ToUpperInvariant()));
            Assert.That(user.PasswordHash, Is.Not.Null.And.Not.EqualTo(Password));
            Assert.That(user.EmailVerified, Is.False);
            Assert.That(user.EmailVerificationCodeHash, Is.Not.Null);
            Assert.That(user.EmailVerificationCodeExpiresAt, Is.GreaterThan(DateTime.UtcNow));
        });
    }

    [Test]
    public async Task Register_WithInvalidPayload_ReturnsValidationProblemAndDoesNotPersist()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest
            {
                Name = "",
                Surname = "",
                Email = "not-an-email",
                Password = "short"
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var problem = await ReadAsync<Dictionary<string, string[]>>(response);
        Assert.Multiple(() =>
        {
            Assert.That(problem.Success, Is.False);
            Assert.That(problem.Message, Is.EqualTo("The request is invalid."));
            Assert.That(problem.Data!.Keys, Does.Contain(nameof(RegisterRequest.Name)));
            Assert.That(problem.Data.Keys, Does.Contain(nameof(RegisterRequest.Surname)));
            Assert.That(problem.Data.Keys, Does.Contain(nameof(RegisterRequest.Email)));
            Assert.That(problem.Data.Keys, Does.Contain(nameof(RegisterRequest.Password)));
        });
        Assert.That(await UserCountAsync(), Is.Zero);
    }

    [Test]
    public async Task Register_WithExistingEmail_ReturnsConflictAndDoesNotDuplicateAccount()
    {
        Assert.That((await RegisterAsync()).StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var response = await RegisterAsync(name: "Other");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        var body = await ReadAsync<object>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.False);
            Assert.That(body.Message, Is.EqualTo("An account with this email already exists."));
            Assert.That(body.Data, Is.Null);
        });
        Assert.That(await UserCountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task VerifyEmail_WithValidCode_VerifiesAccountAndIssuesUsableToken()
    {
        await RegisterAsync();

        var response = await VerifyEmailAsync(DeterministicVerificationCodeService.Code);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<AuthTokenResponse>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.True);
            Assert.That(body.Message, Is.EqualTo("Email verified successfully."));
            Assert.That(body.Data, Is.Not.Null);
            Assert.That(body.Data!.AccessToken, Is.Not.Empty);
            Assert.That(body.Data.Profile.Email, Is.EqualTo(Email));
            Assert.That(body.Data.Profile.EmailVerified, Is.True);
        });

        var user = await SingleUserAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.EmailVerified, Is.True);
            Assert.That(user.EmailVerificationCodeHash, Is.Null);
            Assert.That(user.EmailVerificationCodeExpiresAt, Is.Null);
        });
        Assert.That(await ActiveTokenCountAsync(user.Id), Is.EqualTo(1));

        using var profileRequest = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", body.Data!.AccessToken);
        var profileResponse = await _client.SendAsync(profileRequest);
        Assert.That(profileResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task VerifyEmail_WithWrongCode_ReturnsBadRequestAndLeavesAccountUnverified()
    {
        await RegisterAsync();

        var response = await VerifyEmailAsync("999999");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var body = await ReadAsync<object>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.False);
            Assert.That(body.Message, Is.EqualTo("The verification code is invalid or has expired."));
        });
        Assert.That((await SingleUserAsync()).EmailVerified, Is.False);
        Assert.That(await TotalTokenCountAsync(), Is.Zero);
    }

    [Test]
    public async Task Login_WithWrongPassword_ReturnsUnauthorizedAndDoesNotCreateChallenge()
    {
        await RegisterVerifiedUserAsync();

        var response = await LoginAsync("wrong-password");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        var body = await ReadAsync<object>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.False);
            Assert.That(body.Message, Is.EqualTo("Invalid email or password."));
        });
        Assert.That((await SingleUserAsync()).SignInOtpChallengeHash, Is.Null);
    }

    [Test]
    public async Task Login_WithUnverifiedAccount_ReturnsUnauthorizedAndRefreshesVerificationCode()
    {
        await RegisterAsync();
        var originalCodeExpiry = (await SingleUserAsync()).EmailVerificationCodeExpiresAt;
        Assert.That(originalCodeExpiry, Is.Not.Null);

        var response = await LoginAsync(Password);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Please verify your email before signing in. A new code has been sent."));
        var user = await SingleUserAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.EmailVerified, Is.False);
            Assert.That(user.EmailVerificationCodeHash, Is.Not.Null);
            Assert.That(user.EmailVerificationCodeExpiresAt, Is.GreaterThanOrEqualTo(originalCodeExpiry!.Value));
            Assert.That(user.SignInOtpChallengeHash, Is.Null);
        });
    }

    [Test]
    public async Task LoginAndVerifyOtp_WithValidCredentials_IssuesUsableTokenAndConsumesChallenge()
    {
        await RegisterVerifiedUserAsync();
        var loginResponse = await LoginAsync(Password);

        Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var login = await ReadAsync<AuthSignInResponse>(loginResponse);
        Assert.Multiple(() =>
        {
            Assert.That(login.Data!.RequiresOtp, Is.True);
            Assert.That(login.Data.Token, Is.Null);
            Assert.That(login.Data.OtpChallengeId, Is.Not.Empty);
            Assert.That(login.Data.OtpCodeLength, Is.EqualTo(6));
            Assert.That(login.Data.MaskedEmail, Does.EndWith("@example.com"));
        });

        var verifyResponse = await _client.PostAsJsonAsync(
            "/api/auth/verify-sign-in-otp",
            new VerifySignInOtpRequest
            {
                OtpChallengeId = login.Data!.OtpChallengeId!,
                Code = DeterministicVerificationCodeService.Code
            });

        Assert.That(verifyResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var verified = await ReadAsync<AuthTokenResponse>(verifyResponse);
        Assert.That(verified.Data!.AccessToken, Is.Not.Empty);

        var user = await SingleUserAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.SignInOtpChallengeHash, Is.Null);
            Assert.That(user.SignInOtpCodeHash, Is.Null);
            Assert.That(user.SignInOtpCodeExpiresAt, Is.Null);
        });
    }

    [Test]
    public async Task VerifySignInOtp_WithWrongCode_ReturnsBadRequestAndPreservesChallenge()
    {
        await RegisterVerifiedUserAsync();
        var login = await ReadAsync<AuthSignInResponse>(await LoginAsync(Password));

        var response = await _client.PostAsJsonAsync(
            "/api/auth/verify-sign-in-otp",
            new VerifySignInOtpRequest
            {
                OtpChallengeId = login.Data!.OtpChallengeId!,
                Code = "999999"
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("The sign-in code is invalid or has expired."));
        var user = await SingleUserAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.SignInOtpChallengeHash, Is.Not.Null);
            Assert.That(user.SignInOtpCodeHash, Is.Not.Null);
        });
    }

    [Test]
    public async Task ResendSignInOtp_WithActiveChallenge_ReturnsRefreshedChallenge()
    {
        await RegisterVerifiedUserAsync();
        var login = await ReadAsync<AuthSignInResponse>(await LoginAsync(Password));

        var response = await _client.PostAsJsonAsync(
            "/api/auth/resend-sign-in-otp",
            new ResendSignInOtpRequest { OtpChallengeId = login.Data!.OtpChallengeId! });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<AuthSignInResponse>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.True);
            Assert.That(body.Message, Is.EqualTo("Sign-in code sent."));
            Assert.That(body.Data!.RequiresOtp, Is.True);
            Assert.That(body.Data.OtpChallengeId, Is.EqualTo(login.Data.OtpChallengeId));
            Assert.That(body.Data.OtpExpiresAt, Is.GreaterThan(DateTime.UtcNow));
        });
    }

    [Test]
    public async Task ResendSignInOtp_WithUnknownChallenge_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/resend-sign-in-otp",
            new ResendSignInOtpRequest { OtpChallengeId = "unknown-challenge" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("The sign-in challenge is invalid or has expired."));
        Assert.That(await UserCountAsync(), Is.Zero);
    }

    [Test]
    public async Task GoogleRegisterAndLogin_WithValidToken_PersistsProviderIdentityAndReturnsUsableSessions()
    {
        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/google/register",
            new GoogleLoginRequest { IdToken = "valid-google-token" });

        Assert.That(registerResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var registered = await ReadAsync<AuthSignInResponse>(registerResponse);
        Assert.Multiple(() =>
        {
            Assert.That(registered.Message, Is.EqualTo("Account created successfully."));
            Assert.That(registered.Data!.RequiresOtp, Is.False);
            Assert.That(registered.Data.OtpChallengeId, Is.Null);
            Assert.That(registered.Data.Token!.AccessToken, Is.Not.Empty);
        });

        var user = await SingleUserAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.GoogleSubject, Is.EqualTo("google-subject-123"));
            Assert.That(user.Email, Is.EqualTo("google.user@example.com"));
            Assert.That(user.EmailVerified, Is.True);
            Assert.That(user.PasswordHash, Is.Null);
        });

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/google",
            new GoogleLoginRequest { IdToken = "valid-google-token" });
        Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var login = await ReadAsync<AuthSignInResponse>(loginResponse);
        Assert.Multiple(() =>
        {
            Assert.That(login.Data!.RequiresOtp, Is.False);
            Assert.That(login.Data.Token!.AccessToken, Is.Not.Empty);
        });
        Assert.That(await UserCountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task GoogleRegister_WithInvalidToken_ReturnsUnauthorizedAndDoesNotPersist()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/google/register",
            new GoogleLoginRequest { IdToken = "invalid-google-token" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("Google registration could not be verified."));
        Assert.That(await UserCountAsync(), Is.Zero);
    }

    [Test]
    public async Task GoogleRegister_WithExistingProviderEmail_ReturnsConflictWithoutDuplicate()
    {
        Assert.That(
            (await _client.PostAsJsonAsync(
                "/api/auth/google/register",
                new GoogleLoginRequest { IdToken = "valid-google-token" })).StatusCode,
            Is.EqualTo(HttpStatusCode.OK));

        var response = await _client.PostAsJsonAsync(
            "/api/auth/google/register",
            new GoogleLoginRequest { IdToken = "valid-google-token" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("An account with this email already exists."));
        Assert.That(await UserCountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task GoogleLogin_WithInvalidToken_ReturnsUnauthorizedAndDoesNotPersist()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/google",
            new GoogleLoginRequest { IdToken = "invalid-google-token" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await ReadAsync<object>(response)).Success, Is.False);
        Assert.That(await UserCountAsync(), Is.Zero);
    }

    [Test]
    public async Task PasswordReset_WithValidCode_ChangesPasswordClearsCodeAndRevokesSessions()
    {
        var accessToken = await RegisterVerifiedUserAsync();

        var requestResponse = await _client.PostAsJsonAsync(
            "/api/auth/password-reset/request",
            new RequestPasswordResetRequest { Email = Email });
        Assert.That(requestResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await SingleUserAsync()).PasswordResetCodeHash, Is.Not.Null);

        var resetResponse = await _client.PostAsJsonAsync(
            "/api/auth/password-reset/confirm",
            new ResetPasswordRequest
            {
                Email = Email,
                Code = DeterministicVerificationCodeService.Code,
                Password = "ReplacementPass456!"
            });

        Assert.That(resetResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var user = await SingleUserAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.PasswordResetCodeHash, Is.Null);
            Assert.That(user.PasswordResetCodeExpiresAt, Is.Null);
        });
        Assert.That(await ActiveTokenCountAsync(user.Id), Is.Zero);

        using var oldSession = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", accessToken);
        Assert.That((await _client.SendAsync(oldSession)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await LoginAsync("ReplacementPass456!")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await LoginAsync(Password)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task PasswordReset_WithWrongCode_PreservesPasswordCodeAndActiveSession()
    {
        var token = await RegisterVerifiedUserAsync();
        await _client.PostAsJsonAsync(
            "/api/auth/password-reset/request",
            new RequestPasswordResetRequest { Email = Email });

        var response = await _client.PostAsJsonAsync(
            "/api/auth/password-reset/confirm",
            new ResetPasswordRequest
            {
                Email = Email,
                Code = "999999",
                Password = "ReplacementPass456!"
            });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("The reset code is invalid or has expired."));
        var user = await SingleUserAsync();
        Assert.That(user.PasswordResetCodeHash, Is.Not.Null);
        Assert.That(await ActiveTokenCountAsync(user.Id), Is.EqualTo(1));
        using var profileRequest = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", token);
        Assert.That((await _client.SendAsync(profileRequest)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task PasswordResetRequest_ForUnknownAccount_ReturnsBadRequestWithoutLeakingState()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/password-reset/request",
            new RequestPasswordResetRequest { Email = "missing@example.com" });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(
            (await ReadAsync<object>(response)).Message,
            Is.EqualTo("No account was found with this email address."));
        Assert.That(await UserCountAsync(), Is.Zero);
    }

    [TestCase("GET", "/api/auth/profile")]
    [TestCase("PUT", "/api/auth/profile")]
    [TestCase("POST", "/api/auth/logout")]
    [TestCase("POST", "/api/auth/refresh")]
    [TestCase("DELETE", "/api/auth/account")]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(new UpdateProfileRequest { Name = "Jane", Surname = "Doe" });
        }

        var response = await _client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Profile_GetAndUpdate_ReturnsAndPersistsAuthenticatedUsersData()
    {
        var token = await RegisterVerifiedUserAsync();

        using var getRequest = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", token);
        var getResponse = await _client.SendAsync(getRequest);
        Assert.That(getResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var original = await ReadAsync<AuthProfile>(getResponse);
        Assert.Multiple(() =>
        {
            Assert.That(original.Data!.Name, Is.EqualTo("Jane"));
            Assert.That(original.Data.Surname, Is.EqualTo("Doe"));
            Assert.That(original.Data.Email, Is.EqualTo(Email));
        });

        using var updateRequest = AuthorizedRequest(
            HttpMethod.Put,
            "/api/auth/profile",
            token,
            new UpdateProfileRequest { Name = "  Janet  ", Surname = "  Smith  " });
        var updateResponse = await _client.SendAsync(updateRequest);

        Assert.That(updateResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var updated = await ReadAsync<AuthProfile>(updateResponse);
        Assert.Multiple(() =>
        {
            Assert.That(updated.Data!.Name, Is.EqualTo("Janet"));
            Assert.That(updated.Data.Surname, Is.EqualTo("Smith"));
        });
        var persisted = await SingleUserAsync();
        Assert.Multiple(() =>
        {
            Assert.That(persisted.Name, Is.EqualTo("Janet"));
            Assert.That(persisted.Surname, Is.EqualTo("Smith"));
        });
    }

    [Test]
    public async Task UpdateProfile_WithInvalidPayload_ReturnsValidationErrorsAndPreservesProfile()
    {
        var token = await RegisterVerifiedUserAsync();
        using var request = AuthorizedRequest(
            HttpMethod.Put,
            "/api/auth/profile",
            token,
            new UpdateProfileRequest { Name = "", Surname = "" });

        var response = await _client.SendAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        var body = await ReadAsync<Dictionary<string, string[]>>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Data!.Keys, Does.Contain(nameof(UpdateProfileRequest.Name)));
            Assert.That(body.Data.Keys, Does.Contain(nameof(UpdateProfileRequest.Surname)));
        });
        var user = await SingleUserAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.Name, Is.EqualTo("Jane"));
            Assert.That(user.Surname, Is.EqualTo("Doe"));
        });
    }

    [Test]
    public async Task Refresh_RevokesOldTokenAndReturnsReplacementSession()
    {
        var oldToken = await RegisterVerifiedUserAsync();
        using var refreshRequest = AuthorizedRequest(HttpMethod.Post, "/api/auth/refresh", oldToken);

        var response = await _client.SendAsync(refreshRequest);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<AuthTokenResponse>(response);
        Assert.That(body.Data!.AccessToken, Is.Not.Empty.And.Not.EqualTo(oldToken));

        using var oldRequest = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", oldToken);
        using var newRequest = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", body.Data.AccessToken);
        var oldResponse = await _client.SendAsync(oldRequest);
        var newResponse = await _client.SendAsync(newRequest);
        Assert.Multiple(() =>
        {
            Assert.That(oldResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(newResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        });

        var user = await SingleUserAsync();
        var totalTokenCount = await TotalTokenCountAsync();
        var activeTokenCount = await ActiveTokenCountAsync(user.Id);
        Assert.Multiple(() =>
        {
            Assert.That(totalTokenCount, Is.EqualTo(2));
            Assert.That(activeTokenCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Logout_RevokesSessionAndPreventsFurtherAuthenticatedRequests()
    {
        var token = await RegisterVerifiedUserAsync();
        using var logoutRequest = AuthorizedRequest(HttpMethod.Post, "/api/auth/logout", token);

        var response = await _client.SendAsync(logoutRequest);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await ReadAsync<object>(response)).Message, Is.EqualTo("Signed out successfully."));
        using var profileRequest = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", token);
        Assert.That(
            (await _client.SendAsync(profileRequest)).StatusCode,
            Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That(await ActiveTokenCountAsync((await SingleUserAsync()).Id), Is.Zero);
    }

    [Test]
    public async Task DeleteAccount_RemovesAuthenticatedAccountAndInvalidatesSession()
    {
        var token = await RegisterVerifiedUserAsync();
        using var deleteRequest = AuthorizedRequest(HttpMethod.Delete, "/api/auth/account", token);

        var response = await _client.SendAsync(deleteRequest);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await ReadAsync<object>(response)).Message, Is.EqualTo("Account deleted successfully."));
        var userCount = await UserCountAsync();
        var tokenCount = await TotalTokenCountAsync();
        Assert.Multiple(() =>
        {
            Assert.That(userCount, Is.Zero);
            Assert.That(tokenCount, Is.Zero);
        });
        using var profileRequest = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", token);
        Assert.That(
            (await _client.SendAsync(profileRequest)).StatusCode,
            Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task MobileRefresh_WithExpiredBearer_RenewsAccountWithoutAWebToken()
    {
        var original = await RegisterMobileUserAsync();
        await AssertBearerLifetimeAsync(original.AccessToken, TimeSpan.FromMinutes(2), original.ExpiresAt);
        await _factory.QueryDatabaseAsync(async database =>
        {
            var access = await database.AccessTokens.SingleAsync();
            access.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            return await database.SaveChangesAsync();
        });

        using var expiredRequest = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", original.AccessToken);
        Assert.That((await _client.SendAsync(expiredRequest)).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        using var renewedResponse = await _client.PostAsJsonAsync(
            "/api/auth/mobile/refresh", new RefreshTokenRequest(original.RefreshToken));
        Assert.That(renewedResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var replacement = (await ReadAsync<MobileAuthTokenResponse>(renewedResponse)).Data!;
        await AssertBearerLifetimeAsync(replacement.AccessToken, TimeSpan.FromMinutes(2), replacement.ExpiresAt);
        using var protectedRequest = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", replacement.AccessToken);
        var protectedResponse = await _client.SendAsync(protectedRequest);
        var person = (await ReadAsync<AuthProfile>(protectedResponse)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(protectedResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(replacement.AccessToken, Is.Not.EqualTo(original.AccessToken));
            Assert.That(replacement.RefreshToken, Is.Not.EqualTo(original.RefreshToken));
            Assert.That(replacement.RefreshExpiresAt, Is.EqualTo(original.RefreshExpiresAt));
            Assert.That(person.Email, Is.EqualTo(Email));
            Assert.That(person.Id, Is.EqualTo(original.Profile.Id));
        });
    }

    [Test]
    public async Task MobileLogout_WithRetiredCredential_RevokesReplacementWithoutChangingWebContract()
    {
        var webBearer = await RegisterVerifiedUserAsync();
        await AssertBearerLifetimeAsync(webBearer, TimeSpan.FromMinutes(30));
        using var login = await _client.PostAsJsonAsync(
            "/api/auth/mobile/login", new LoginRequest { Email = Email, Password = Password });
        var challenge = (await ReadAsync<MobileAuthSignInResponse>(login)).Data!;
        Assert.Multiple(() =>
        {
            Assert.That(challenge.RequiresOtp, Is.True);
            Assert.That(challenge.Token, Is.Null);
        });
        using var verified = await _client.PostAsJsonAsync("/api/auth/mobile/verify-sign-in-otp", new VerifySignInOtpRequest
        {
            OtpChallengeId = challenge.OtpChallengeId!,
            Code = DeterministicVerificationCodeService.Code
        });
        Assert.That(verified.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var original = (await ReadAsync<MobileAuthTokenResponse>(verified)).Data!;
        await AssertBearerLifetimeAsync(original.AccessToken, TimeSpan.FromMinutes(2), original.ExpiresAt);
        using var rotated = await _client.PostAsJsonAsync(
            "/api/auth/mobile/refresh", new RefreshTokenRequest(original.RefreshToken));
        var replacement = (await ReadAsync<MobileAuthTokenResponse>(rotated)).Data!;

        using var signedOut = await _client.PostAsJsonAsync(
            "/api/auth/mobile/logout", new RefreshTokenRequest(original.RefreshToken));
        using var expired = await _client.PostAsJsonAsync(
            "/api/auth/mobile/refresh", new RefreshTokenRequest(replacement.RefreshToken));
        using var mobileProfile = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", replacement.AccessToken);
        using var webProfile = AuthorizedRequest(HttpMethod.Get, "/api/auth/profile", webBearer);
        var mobileResponse = await _client.SendAsync(mobileProfile);
        var webResponse = await _client.SendAsync(webProfile);
        Assert.Multiple(() =>
        {
            Assert.That(signedOut.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(expired.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(mobileResponse.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(webResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        });
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task MobileGoogleAvailability_WithoutAuthentication_ReturnsCurrentUncachedFlag(bool enabled)
    {
        _factory.FeatureAvailabilityService.IsEnabledAsync(FeatureNames.MobileGoogleAuthentication, Arg.Any<CancellationToken>())
            .Returns(enabled);

        using var response = await _client.GetAsync("/api/auth/mobile/google/availability");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var body = await ReadAsync<bool>(response);
        Assert.Multiple(() =>
        {
            Assert.That(body.Success, Is.True);
            Assert.That(body.Data, Is.EqualTo(enabled));
            Assert.That(response.Headers.CacheControl?.NoStore, Is.True);
        });
    }

    [Test]
    public async Task MobileGoogleEndpoints_FlagDisabled_RejectRequestsWithoutChangingWebAuth()
    {
        _factory.FeatureAvailabilityService.IsEnabledAsync(FeatureNames.MobileGoogleAuthentication, Arg.Any<CancellationToken>())
            .Returns(false);
        var request = new GoogleLoginRequest { IdToken = "valid-google-token" };

        using var register = await _client.PostAsJsonAsync("/api/auth/mobile/google/register", request);
        using var signIn = await _client.PostAsJsonAsync("/api/auth/mobile/google", request);
        foreach (var response in new[] { register, signIn })
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Forbidden));
            var body = await ReadAsync<object>(response);
            Assert.Multiple(() =>
            {
                Assert.That(body.Success, Is.False);
                Assert.That(body.Message, Is.EqualTo("Google sign-in and registration are not available in the mobile app."));
                Assert.That(body.Data, Is.Null);
            });
        }

        Assert.That(await UserCountAsync(), Is.Zero);
        using var webRegister = await _client.PostAsJsonAsync("/api/auth/google/register", request);
        using var webSignIn = await _client.PostAsJsonAsync("/api/auth/google", request);
        Assert.Multiple(() =>
        {
            Assert.That(webRegister.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(webSignIn.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        });
        Assert.That(await UserCountAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task MobileGoogleRegisterAndSignIn_IssueTwoMinuteBearers()
    {
        _factory.FeatureAvailabilityService.IsEnabledAsync(FeatureNames.MobileGoogleAuthentication, Arg.Any<CancellationToken>())
            .Returns(true);
        var request = new GoogleLoginRequest { IdToken = "valid-google-token" };
        using var register = await _client.PostAsJsonAsync("/api/auth/mobile/google/register", request);
        Assert.That(register.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var created = (await ReadAsync<MobileAuthSignInResponse>(register)).Data!.Token!;
        await AssertBearerLifetimeAsync(created.AccessToken, TimeSpan.FromMinutes(2), created.ExpiresAt);

        using var signIn = await _client.PostAsJsonAsync("/api/auth/mobile/google", request);
        Assert.That(signIn.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var signedIn = (await ReadAsync<MobileAuthSignInResponse>(signIn)).Data!.Token!;
        await AssertBearerLifetimeAsync(signedIn.AccessToken, TimeSpan.FromMinutes(2), signedIn.ExpiresAt);
    }

    private async Task AssertBearerLifetimeAsync(string bearer, TimeSpan lifetime, DateTime? reportedExpiry = null)
    {
        var hash = TokenHasher.Hash(bearer);
        var token = await _factory.QueryDatabaseAsync(db =>
            db.AccessTokens.AsNoTracking().SingleAsync(item => item.TokenHash == hash));
        Assert.That(token.ExpiresAt - token.CreatedAt, Is.EqualTo(lifetime));
        if (reportedExpiry.HasValue)
        {
            Assert.That(token.ExpiresAt, Is.EqualTo(reportedExpiry.Value));
        }
    }

    private async Task<MobileAuthTokenResponse> RegisterMobileUserAsync()
    {
        Assert.That((await RegisterAsync()).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        using var verified = await _client.PostAsJsonAsync("/api/auth/mobile/verify-email",
            new VerifyEmailRequest { Email = Email, Code = DeterministicVerificationCodeService.Code });
        Assert.That(verified.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        return (await ReadAsync<MobileAuthTokenResponse>(verified)).Data!;
    }

    private Task<HttpResponseMessage> RegisterAsync(string name = "Jane") =>
        _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest
            {
                Name = name,
                Surname = "Doe",
                Email = Email,
                Password = Password
            });

    private Task<HttpResponseMessage> VerifyEmailAsync(string code) =>
        _client.PostAsJsonAsync(
            "/api/auth/verify-email",
            new VerifyEmailRequest { Email = Email, Code = code });

    private Task<HttpResponseMessage> LoginAsync(string password) =>
        _client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest { Email = Email, Password = password });

    private async Task<string> RegisterVerifiedUserAsync()
    {
        Assert.That((await RegisterAsync()).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var verifyResponse = await VerifyEmailAsync(DeterministicVerificationCodeService.Code);
        Assert.That(verifyResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        return (await ReadAsync<AuthTokenResponse>(verifyResponse)).Data!.AccessToken;
    }

    private static async Task<ApiResponse<T>> ReadAsync<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<ApiResponse<T>>()
        ?? throw new AssertionException("The API response body was empty.");

    private static HttpRequestMessage AuthorizedRequest<T>(
        HttpMethod method,
        string path,
        string token,
        T? body = default)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }

    private static HttpRequestMessage AuthorizedRequest(
        HttpMethod method,
        string path,
        string token) =>
        AuthorizedRequest<object>(method, path, token);

    private Task<AuthUser> SingleUserAsync() =>
        _factory.QueryDatabaseAsync(database => database.Users.AsNoTracking().SingleAsync());

    private Task<int> UserCountAsync() =>
        _factory.QueryDatabaseAsync(database => database.Users.CountAsync());

    private Task<int> TotalTokenCountAsync() =>
        _factory.QueryDatabaseAsync(database => database.AccessTokens.CountAsync());

    private Task<int> ActiveTokenCountAsync(string userId) =>
        _factory.QueryDatabaseAsync(
            database => database.AccessTokens.CountAsync(
                token => token.UserId == userId && token.RevokedAt == null));

}
