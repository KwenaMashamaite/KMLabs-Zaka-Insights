using System.Net.Http.Headers;
using System.Security.Claims;
using KMLabs.ZakaInsights.Web.Features.Auth.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Web.Auth
{
    public static class WebAuthEndpoints
    {
        private const string SignInOtpChallengeCookie = "__Host-ZakaSignInOtpChallenge";

        public static IEndpointRouteBuilder MapWebAuthEndpoints(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/auth/login", LoginAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/register", RegisterAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/verify-email", VerifyEmailAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/verify-sign-in-otp", VerifySignInOtpAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/resend-sign-in-otp", ResendSignInOtpAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/password-reset/request", RequestPasswordResetAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/password-reset/confirm", ResetPasswordAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/google", GoogleLoginAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/google/register", GoogleRegisterAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/profile", UpdateProfileAsync).DisableAntiforgery().RequireAuthorization();
            endpoints.MapPost("/auth/logout", LogoutAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/refresh", RefreshSessionAsync).DisableAntiforgery().RequireAuthorization();
            endpoints.MapGet("/auth/session", (Delegate)GetSessionAsync).RequireAuthorization();
            endpoints.MapGet("/auth/session-expired", SessionExpiredAsync);
            endpoints.MapPost("/auth/account/delete", DeleteAccountAsync).DisableAntiforgery().RequireAuthorization();

            return endpoints;
        }

        private static async Task<IResult> SessionExpiredAsync(
            string? returnUrl,
            string? reason,
            HttpContext httpContext)
        {
            await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var reasonQuery = string.Equals(reason, "inactivity", StringComparison.OrdinalIgnoreCase)
                ? "inactivityTimeout=true"
                : "sessionExpired=true";
            var target = $"/login?{reasonQuery}&returnUrl={Uri.EscapeDataString(SafeReturnUrl(returnUrl))}";
            return Results.Redirect(target);
        }

        private static async Task<IResult> LoginAsync(
            [FromForm] LoginForm form,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var response = await PostAsync<LoginForm, AuthSignInResponse>(
                httpClientFactory,
                "api/auth/login",
                form,
                ct);

            if (!response.Success || response.Data == null)
            {
                return RedirectWithError("/login", response.Message, form.Email);
            }

            if (response.Data.RequiresOtp)
            {
                return RedirectToOtp(httpContext, response.Data, form.ReturnUrl);
            }

            if (response.Data.Token == null)
            {
                return RedirectWithError("/login", "Sign-in could not be completed.", form.Email);
            }

            await SignInAsync(httpContext, response.Data.Token);
            return Results.Redirect(SafeReturnUrl(form.ReturnUrl));
        }

        private static async Task<IResult> RegisterAsync(
            [FromForm] RegisterForm form,
            IHttpClientFactory httpClientFactory,
            CancellationToken ct)
        {
            if (!string.Equals(form.Password, form.ConfirmPassword, StringComparison.Ordinal))
            {
                return RedirectWithError("/register", "Passwords do not match.", form.Email);
            }

            var response = await PostAsync<RegisterForm, object>(
                httpClientFactory,
                "api/auth/register",
                form,
                ct);

            return response.Success
                ? Results.Redirect($"/verify-email?email={Uri.EscapeDataString(form.Email)}")
                : RedirectWithError("/register", response.Message, form.Email);
        }

        private static async Task<IResult> VerifyEmailAsync(
            [FromForm] VerifyEmailForm form,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var response = await PostAsync<VerifyEmailForm, AuthTokenResponse>(
                httpClientFactory,
                "api/auth/verify-email",
                form,
                ct);

            if (!response.Success || response.Data == null)
            {
                return RedirectWithError("/verify-email", response.Message, form.Email);
            }

            await SignInAsync(httpContext, response.Data);
            return Results.Redirect("/overview");
        }

        private static async Task<IResult> VerifySignInOtpAsync(
            [FromForm] VerifySignInOtpForm form,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var challengeId = GetOtpChallengeId(httpContext);
            if (string.IsNullOrWhiteSpace(challengeId))
            {
                return Results.Redirect("/login?error=Sign-in verification has expired. Please sign in again.");
            }

            var request = new VerifySignInOtpRequest(challengeId, form.Code);
            var response = await PostAsync<VerifySignInOtpRequest, AuthTokenResponse>(
                httpClientFactory,
                "api/auth/verify-sign-in-otp",
                request,
                ct);

            if (!response.Success || response.Data == null)
            {
                return RedirectWithError(
                    BuildOtpPath(form.MaskedEmail, form.ExpiresAt, form.CodeLength, form.ReturnUrl),
                    response.Message);
            }

            ClearOtpChallenge(httpContext);
            await SignInAsync(httpContext, response.Data);
            return Results.Redirect(SafeReturnUrl(form.ReturnUrl));
        }

        private static async Task<IResult> ResendSignInOtpAsync(
            [FromForm] ResendSignInOtpForm form,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var challengeId = GetOtpChallengeId(httpContext);
            if (string.IsNullOrWhiteSpace(challengeId))
            {
                return Results.Redirect("/login?error=Sign-in verification has expired. Please sign in again.");
            }

            var response = await PostAsync<ResendSignInOtpRequest, AuthSignInResponse>(
                httpClientFactory,
                "api/auth/resend-sign-in-otp",
                new ResendSignInOtpRequest(challengeId),
                ct);

            if (!response.Success || response.Data == null)
            {
                return RedirectWithError(
                    BuildOtpPath(form.MaskedEmail, form.ExpiresAt, form.CodeLength, form.ReturnUrl),
                    response.Message);
            }

            return RedirectToOtp(httpContext, response.Data, form.ReturnUrl);
        }

        private static async Task<IResult> RequestPasswordResetAsync(
            [FromForm] RequestPasswordResetForm form,
            IHttpClientFactory httpClientFactory,
            CancellationToken ct)
        {
            var response = await PostAsync<RequestPasswordResetForm, object>(
                httpClientFactory,
                "api/auth/password-reset/request",
                form,
                ct);

            return response.Success
                ? Results.Redirect($"/reset-password?email={Uri.EscapeDataString(form.Email)}&requested=true")
                : RedirectWithError("/forgot-password", response.Message, form.Email);
        }

        private static async Task<IResult> ResetPasswordAsync(
            [FromForm] ResetPasswordForm form,
            IHttpClientFactory httpClientFactory,
            CancellationToken ct)
        {
            if (!string.Equals(form.Password, form.ConfirmPassword, StringComparison.Ordinal))
            {
                return RedirectWithError("/reset-password", "Passwords do not match.", form.Email);
            }

            var request = new ResetPasswordRequest(form.Email, form.Code, form.Password);

            var response = await PostAsync<ResetPasswordRequest, object>(
                httpClientFactory,
                "api/auth/password-reset/confirm",
                request,
                ct);

            return response.Success
                ? Results.Redirect("/login?passwordReset=true")
                : RedirectWithError("/reset-password", response.Message, form.Email);
        }

        private static async Task<IResult> GoogleLoginAsync(
            [FromForm] GoogleLoginForm form,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var response = await PostAsync<GoogleLoginForm, AuthSignInResponse>(
                httpClientFactory,
                "api/auth/google",
                form,
                ct);

            if (!response.Success || response.Data == null)
            {
                return RedirectWithError("/login", response.Message, null);
            }

            if (response.Data.RequiresOtp)
            {
                return RedirectToOtp(httpContext, response.Data, "/overview");
            }

            if (response.Data.Token == null)
            {
                return RedirectWithError("/login", "Sign-in could not be completed.", null);
            }

            await SignInAsync(httpContext, response.Data.Token);
            return Results.Redirect("/overview");
        }

        private static async Task<IResult> GoogleRegisterAsync(
            [FromForm] GoogleLoginForm form,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var response = await PostAsync<GoogleLoginForm, AuthSignInResponse>(
                httpClientFactory,
                "api/auth/google/register",
                form,
                ct);

            if (!response.Success || response.Data == null)
            {
                return RedirectWithError("/register", response.Message, null);
            }

            if (response.Data.RequiresOtp)
            {
                return RedirectToOtp(httpContext, response.Data, "/overview");
            }

            if (response.Data.Token == null)
            {
                return RedirectWithError("/register", "Account could not be created.", null);
            }

            await SignInAsync(httpContext, response.Data.Token);
            return Results.Redirect("/overview");
        }

        private static async Task<IResult> UpdateProfileAsync(
            [FromForm] ProfileForm form,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var token = httpContext.User.FindFirst("access_token")?.Value;
            if (string.IsNullOrWhiteSpace(token))
            {
                return Results.Redirect("/login");
            }

            var response = await PutAsync<ProfileForm, AuthProfile>(
                httpClientFactory,
                "api/auth/profile",
                form,
                token,
                ct);

            if (!response.Success || response.Data == null)
            {
                return RedirectWithError("/profile", response.Message);
            }

            var authentication = await httpContext.AuthenticateAsync(
                CookieAuthenticationDefaults.AuthenticationScheme);
            var accessTokenExpiry = GetAccessTokenExpiry(httpContext.User) ??
                authentication.Properties?.ExpiresUtc;
            await RefreshProfileClaimsAsync(
                httpContext,
                response.Data,
                token,
                accessTokenExpiry?.UtcDateTime);
            return Results.Redirect("/profile?saved=true");
        }

        private static async Task<IResult> LogoutAsync(
            [FromQuery] string? reason,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var token = httpContext.User.FindFirst("access_token")?.Value;
            if (!string.IsNullOrWhiteSpace(token))
            {
                var client = httpClientFactory.CreateClient("ZakaInsightsApi");
                using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/logout");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                await client.SendAsync(request, ct);
            }

            await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return reason switch
            {
                "inactivity" => Results.Redirect("/login?inactivityTimeout=true"),
                "token-expired" => Results.Redirect("/login?sessionExpired=true"),
                _ => Results.Redirect("/login")
            };
        }

        private static async Task<IResult> RefreshSessionAsync(
            string? returnUrl,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var expectsJson = httpContext.Request.Headers.Accept.ToString()
                .Contains("application/json", StringComparison.OrdinalIgnoreCase);
            var currentToken = httpContext.User.FindFirst("access_token")?.Value;
            if (string.IsNullOrWhiteSpace(currentToken))
            {
                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return expectsJson
                    ? Results.Unauthorized()
                    : Results.Redirect("/login?sessionExpired=true");
            }

            var client = httpClientFactory.CreateClient("ZakaInsightsApi");
            using var request = new HttpRequestMessage(HttpMethod.Post, "api/auth/refresh");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", currentToken);
            using var response = await client.SendAsync(request, ct);
            var refresh = await ReadEnvelopeAsync<AuthTokenResponse>(response, ct);

            if (!response.IsSuccessStatusCode || !refresh.Success || refresh.Data == null)
            {
                if (expectsJson)
                {
                    return Results.Unauthorized();
                }

                await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return Results.Redirect("/login?sessionExpired=true");
            }

            await SignInAsync(httpContext, refresh.Data);
            return expectsJson
                ? Results.Ok(refresh.Data)
                : Results.Redirect(SafeReturnUrl(returnUrl));
        }

        private static async Task<IResult> GetSessionAsync(HttpContext httpContext)
        {
            var expiresAt = GetAccessTokenExpiry(httpContext.User);
            if (!expiresAt.HasValue)
            {
                var authentication = await httpContext.AuthenticateAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme);
                expiresAt = authentication.Properties?.ExpiresUtc;
            }

            return Results.Ok(new { expiresAt });
        }

        private static DateTimeOffset? GetAccessTokenExpiry(ClaimsPrincipal principal)
        {
            return DateTimeOffset.TryParse(
                principal.FindFirst("access_token_expires_at")?.Value,
                out var claimExpiry)
                ? claimExpiry
                : null;
        }

        private static async Task<IResult> DeleteAccountAsync(
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var token = httpContext.User.FindFirst("access_token")?.Value;
            if (string.IsNullOrWhiteSpace(token))
            {
                return Results.Redirect("/login");
            }

            var response = await DeleteAsync<object>(
                httpClientFactory,
                "api/auth/account",
                token,
                ct);

            if (!response.Success)
            {
                return RedirectWithError("/profile", response.Message);
            }

            await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect("/login?accountDeleted=true");
        }

        private static async Task<ApiEnvelope<TResponse>> PostAsync<TRequest, TResponse>(
            IHttpClientFactory httpClientFactory,
            string endpoint,
            TRequest request,
            CancellationToken ct)
        {
            var client = httpClientFactory.CreateClient("ZakaInsightsApi");
            var response = await client.PostAsJsonAsync(endpoint, request, ct);
            return await ReadEnvelopeAsync<TResponse>(response, ct);
        }

        private static async Task<ApiEnvelope<TResponse>> PutAsync<TRequest, TResponse>(
            IHttpClientFactory httpClientFactory,
            string endpoint,
            TRequest request,
            string token,
            CancellationToken ct)
        {
            var client = httpClientFactory.CreateClient("ZakaInsightsApi");
            using var message = new HttpRequestMessage(HttpMethod.Put, endpoint)
            {
                Content = JsonContent.Create(request)
            };
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.SendAsync(message, ct);
            return await ReadEnvelopeAsync<TResponse>(response, ct);
        }

        private static async Task<ApiEnvelope<TResponse>> DeleteAsync<TResponse>(
            IHttpClientFactory httpClientFactory,
            string endpoint,
            string token,
            CancellationToken ct)
        {
            var client = httpClientFactory.CreateClient("ZakaInsightsApi");
            using var message = new HttpRequestMessage(HttpMethod.Delete, endpoint);
            message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var response = await client.SendAsync(message, ct);
            return await ReadEnvelopeAsync<TResponse>(response, ct);
        }

        private static async Task<ApiEnvelope<T>> ReadEnvelopeAsync<T>(HttpResponseMessage response, CancellationToken ct)
        {
            var envelope = await response.Content.ReadFromJsonAsync<ApiEnvelope<T>>(cancellationToken: ct);
            if (envelope != null)
            {
                return envelope;
            }

            return new ApiEnvelope<T>(
                response.IsSuccessStatusCode,
                response.IsSuccessStatusCode ? "Request completed." : "Request failed.",
                default);
        }

        private static async Task SignInAsync(HttpContext httpContext, AuthTokenResponse token)
        {
            await RefreshProfileClaimsAsync(httpContext, token.Profile, token.AccessToken, token.ExpiresAt);
        }

        private static async Task RefreshProfileClaimsAsync(
            HttpContext httpContext,
            AuthProfile profile,
            string token,
            DateTime? expiresAt = null)
        {
            var effectiveExpiry = expiresAt.HasValue
                ? new DateTimeOffset(expiresAt.Value.ToUniversalTime())
                : DateTimeOffset.UtcNow.AddHours(2);
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, profile.Id),
                new(ClaimTypes.GivenName, profile.Name),
                new(ClaimTypes.Surname, profile.Surname),
                new(ClaimTypes.Email, profile.Email),
                new("access_token", token),
                new("access_token_expires_at", effectiveExpiry.ToString("O"))
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var properties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = effectiveExpiry
            };

            await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        }

        private static IResult RedirectWithError(string path, string message, string? email)
        {
            var separator = path.Contains('?') ? "&" : "?";
            var target = $"{path}{separator}error={Uri.EscapeDataString(message)}";

            if (!string.IsNullOrWhiteSpace(email))
            {
                target += $"&email={Uri.EscapeDataString(email)}";
            }

            return Results.Redirect(target);
        }

        private static IResult RedirectWithError(string path, string message) =>
            RedirectWithError(path, message, null);

        private static IResult RedirectToOtp(
            HttpContext httpContext,
            AuthSignInResponse signIn,
            string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(signIn.OtpChallengeId) || !signIn.OtpExpiresAt.HasValue)
            {
                return RedirectWithError("/login", "Sign-in verification could not be started.");
            }

            SetOtpChallenge(httpContext, signIn.OtpChallengeId, signIn.OtpExpiresAt.Value);

            var expiresAt = new DateTimeOffset(signIn.OtpExpiresAt.Value).ToUnixTimeSeconds();
            var target = $"/verify-sign-in?maskedEmail={Uri.EscapeDataString(signIn.MaskedEmail)}&expiresAt={expiresAt}&codeLength={signIn.OtpCodeLength}";
            var safeReturnUrl = SafeReturnUrl(returnUrl);

            if (!string.IsNullOrWhiteSpace(safeReturnUrl))
            {
                target += $"&returnUrl={Uri.EscapeDataString(safeReturnUrl)}";
            }

            return Results.Redirect(target);
        }

        private static string? GetOtpChallengeId(HttpContext httpContext)
        {
            return httpContext.Request.Cookies.TryGetValue(SignInOtpChallengeCookie, out var value)
                ? value
                : null;
        }

        private static void SetOtpChallenge(HttpContext httpContext, string challengeId, DateTime expiresAt)
        {
            httpContext.Response.Cookies.Append(
                SignInOtpChallengeCookie,
                challengeId,
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = true,
                    SameSite = SameSiteMode.Strict,
                    Path = "/",
                    Expires = new DateTimeOffset(expiresAt)
                });
        }

        private static void ClearOtpChallenge(HttpContext httpContext)
        {
            httpContext.Response.Cookies.Delete(SignInOtpChallengeCookie, new CookieOptions
            {
                Path = "/"
            });
        }

        private static string BuildOtpPath(
            string? maskedEmail,
            long expiresAt,
            int codeLength,
            string? returnUrl)
        {
            var target = "/verify-sign-in";
            var separator = "?";

            if (!string.IsNullOrWhiteSpace(maskedEmail))
            {
                target += $"{separator}maskedEmail={Uri.EscapeDataString(maskedEmail)}";
                separator = "&";
            }

            if (expiresAt > 0)
            {
                target += $"{separator}expiresAt={expiresAt}";
                separator = "&";
            }

            if (codeLength > 0)
            {
                target += $"{separator}codeLength={codeLength}";
                separator = "&";
            }

            target += $"{separator}returnUrl={Uri.EscapeDataString(SafeReturnUrl(returnUrl))}";
            return target;
        }

        private static string SafeReturnUrl(string? returnUrl)
        {
            return string.IsNullOrWhiteSpace(returnUrl) ||
                !returnUrl.StartsWith("/", StringComparison.Ordinal) ||
                returnUrl.StartsWith("//", StringComparison.Ordinal) ||
                returnUrl.StartsWith("/\\", StringComparison.Ordinal)
                ? "/overview"
                : returnUrl;
        }
    }
}
