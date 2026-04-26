using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using KMLabs.ZakaInsights.Web.Features.Auth.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Web.Auth
{
    public static class WebAuthEndpoints
    {
        public static IEndpointRouteBuilder MapWebAuthEndpoints(this IEndpointRouteBuilder endpoints)
        {
            endpoints.MapPost("/auth/login", LoginAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/register", RegisterAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/verify-email", VerifyEmailAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/google", GoogleLoginAsync).DisableAntiforgery();
            endpoints.MapPost("/auth/profile", UpdateProfileAsync).DisableAntiforgery().RequireAuthorization();
            endpoints.MapPost("/auth/logout", LogoutAsync).DisableAntiforgery().RequireAuthorization();
            endpoints.MapPost("/auth/account/delete", DeleteAccountAsync).DisableAntiforgery().RequireAuthorization();

            return endpoints;
        }

        private static async Task<IResult> LoginAsync(
            [FromForm] LoginForm form,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var response = await PostAsync<LoginForm, AuthTokenResponse>(
                httpClientFactory,
                "api/auth/login",
                form,
                ct);

            if (!response.Success || response.Data == null)
            {
                return RedirectWithError("/login", response.Message, form.Email);
            }

            await SignInAsync(httpContext, response.Data);
            return Results.Redirect(SafeReturnUrl(form.ReturnUrl));
        }

        private static async Task<IResult> RegisterAsync(
            [FromForm] RegisterForm form,
            IHttpClientFactory httpClientFactory,
            CancellationToken ct)
        {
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
            return Results.Redirect("/insights");
        }

        private static async Task<IResult> GoogleLoginAsync(
            [FromForm] GoogleLoginForm form,
            IHttpClientFactory httpClientFactory,
            HttpContext httpContext,
            CancellationToken ct)
        {
            var response = await PostAsync<GoogleLoginForm, AuthTokenResponse>(
                httpClientFactory,
                "api/auth/google",
                form,
                ct);

            if (!response.Success || response.Data == null)
            {
                return RedirectWithError("/login", response.Message, null);
            }

            await SignInAsync(httpContext, response.Data);
            return Results.Redirect("/insights");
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
                return RedirectWithError("/profile", response.Message, null);
            }

            await RefreshProfileClaimsAsync(httpContext, response.Data, token);
            return Results.Redirect("/profile?saved=true");
        }

        private static async Task<IResult> LogoutAsync(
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
            return Results.Redirect("/login");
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
                return RedirectWithError("/profile", response.Message, null);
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
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, profile.Id),
                new(ClaimTypes.GivenName, profile.Name),
                new(ClaimTypes.Surname, profile.Surname),
                new(ClaimTypes.Email, profile.Email),
                new("access_token", token)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var properties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = expiresAt ?? DateTimeOffset.UtcNow.AddHours(2)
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

        private static string SafeReturnUrl(string? returnUrl)
        {
            return string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith("/", StringComparison.Ordinal)
                ? "/insights"
                : returnUrl;
        }
    }
}
