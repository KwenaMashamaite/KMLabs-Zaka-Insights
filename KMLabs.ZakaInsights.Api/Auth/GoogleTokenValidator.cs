using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Api.Auth
{
    public sealed class GoogleTokenValidator : IGoogleTokenValidator
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;

        public GoogleTokenValidator(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<GoogleAuthProfile?> ValidateAsync(string idToken, CancellationToken ct = default)
        {
            var clientId = GetRequiredString("Authentication:Google:ClientId");
            var client = _httpClientFactory.CreateClient();
            var response = await client.GetAsync(
                $"https://oauth2.googleapis.com/tokeninfo?id_token={Uri.EscapeDataString(idToken)}",
                ct);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var info = await response.Content.ReadFromJsonAsync<GoogleTokenInfo>(cancellationToken: ct);
            if (info == null ||
                !string.Equals(info.aud, clientId, StringComparison.Ordinal) ||
                !string.Equals(info.email_verified, "true", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return new GoogleAuthProfile(
                info.sub,
                info.email,
                GetRequiredProfileValue(info.given_name, "given_name"),
                GetRequiredProfileValue(info.family_name, "family_name"));
        }

        private string GetRequiredString(string key)
        {
            var value = _configuration[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Required configuration value '{key}' is missing.");
            }

            return value.Trim();
        }

        private static string GetRequiredProfileValue(string? value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"Google profile value '{fieldName}' is missing.");
            }

            return value.Trim();
        }
    }
}
