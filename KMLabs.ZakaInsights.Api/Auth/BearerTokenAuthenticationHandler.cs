using System.Security.Claims;
using System.Text.Encodings.Web;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models.Auth;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Api.Auth
{
    /// <summary>
    /// Authenticates user sessions and personal access tokens supplied through the bearer authorization header.
    /// </summary>
    public sealed class BearerTokenAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        /// <summary>
        /// Gets the bearer authentication scheme name.
        /// </summary>
        public const string SchemeName = "Bearer";

        private readonly IAuthService _authService;
        private readonly IPersonalAccessTokenService _personalAccessTokenService;

        /// <summary>
        /// Creates a bearer token authentication handler.
        /// </summary>
        /// <param name="options">The authentication scheme options.</param>
        /// <param name="logger">The authentication logger factory.</param>
        /// <param name="encoder">The URL encoder.</param>
        /// <param name="authService">The service that validates signed-in user sessions.</param>
        /// <param name="personalAccessTokenService">The service that validates personal access tokens.</param>
        public BearerTokenAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IAuthService authService,
            IPersonalAccessTokenService personalAccessTokenService)
            : base(options, logger, encoder)
        {
            _authService = authService;
            _personalAccessTokenService = personalAccessTokenService;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var header = Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(header) ||
                !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            {
                return AuthenticateResult.NoResult();
            }

            var token = header["Bearer ".Length..].Trim();
            if (string.IsNullOrWhiteSpace(token))
            {
                return AuthenticateResult.Fail("Missing bearer token.");
            }

            if (token.StartsWith(PersonalAccessTokenDefaults.SecretPrefix, StringComparison.Ordinal))
            {
                var personalToken = await _personalAccessTokenService.ValidateAsync(token, Context.RequestAborted);
                if (personalToken is null)
                {
                    return AuthenticateResult.Fail("Invalid personal access token.");
                }

                var personalClaims = new List<Claim>
                {
                    new(ClaimTypes.NameIdentifier, personalToken.UserId),
                    new("credential_type", "personal_access_token")
                };
                if (personalToken.CanReadBudgets)
                {
                    personalClaims.Add(new Claim(
                        "scope",
                        PersonalAccessTokenPermissionNames.BudgetsRead));
                }

                if (personalToken.CanWriteBudgets)
                {
                    personalClaims.Add(new Claim(
                        "scope",
                        PersonalAccessTokenPermissionNames.BudgetsWrite));
                }

                if (personalToken.CanReadBudgetProposal)
                {
                    personalClaims.Add(new Claim(
                        "scope",
                        PersonalAccessTokenPermissionNames.BudgetProposalRead));
                }

                if (personalToken.CanReadBudgetItems)
                {
                    personalClaims.Add(new Claim(
                        "scope",
                        PersonalAccessTokenPermissionNames.BudgetItemsRead));
                }

                if (personalToken.CanWriteBudgetItems)
                {
                    personalClaims.Add(new Claim(
                        "scope",
                        PersonalAccessTokenPermissionNames.BudgetItemsWrite));
                }

                if (personalToken.CanReadBudgetItemTransactions)
                {
                    personalClaims.Add(new Claim(
                        "scope",
                        PersonalAccessTokenPermissionNames.BudgetItemTransactionsRead));
                }

                return Success(personalClaims);
            }

            var profile = await _authService.ValidateAccessTokenAsync(token, Context.RequestAborted);
            if (profile == null)
            {
                return AuthenticateResult.Fail("Invalid bearer token.");
            }

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, profile.Id),
                new Claim(ClaimTypes.Email, profile.Email),
                new Claim(ClaimTypes.GivenName, profile.Name),
                new Claim(ClaimTypes.Surname, profile.Surname),
                new Claim("credential_type", "session")
            };

            return Success(claims);
        }

        private static AuthenticateResult Success(IEnumerable<Claim> claims)
        {
            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);
            return AuthenticateResult.Success(ticket);
        }
    }
}
