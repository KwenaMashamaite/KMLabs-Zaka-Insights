using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace KMLabs.ZakaInsights.Api.Auth;

/// <summary>Fails closed unless a verified session belongs to a host-provisioned immutable account ID.</summary>
public sealed class SuperAdminSessionAuthorizationHandler(IConfiguration configuration)
    : AuthorizationHandler<SuperAdminSessionRequirement>
{
    /// <inheritdoc />
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, SuperAdminSessionRequirement requirement)
    {
        if (IsAuthorizedSession(context.User, configuration))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }

    internal static bool IsAuthorizedSession(ClaimsPrincipal? principal, IConfiguration? configuration)
    {
        if (principal is null || configuration is null)
        {
            return false;
        }

        var allowedIds = configuration.GetSection("Authorization:SuperAdminUserIds").GetChildren();
        return principal.Identities.Any(identity =>
        {
            if (!identity.IsAuthenticated || !identity.HasClaim("credential_type", "session"))
            {
                return false;
            }

            var id = identity.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return !string.IsNullOrWhiteSpace(id) &&
                allowedIds.Any(option => string.Equals(option.Value, id, StringComparison.Ordinal));
        });
    }
}
