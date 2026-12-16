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
        var id = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (context.User.Identity?.IsAuthenticated == true && context.User.HasClaim("credential_type", "session") &&
            !string.IsNullOrWhiteSpace(id) &&
            configuration.GetSection("Authorization:SuperAdminUserIds").GetChildren().Any(option => string.Equals(option.Value, id, StringComparison.Ordinal)))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
