using Microsoft.AspNetCore.Authorization;

namespace KMLabs.ZakaInsights.Api.Auth;

/// <summary>Requires a host-provisioned account using an authenticated browser session.</summary>
public sealed class SuperAdminSessionRequirement : IAuthorizationRequirement
{
}
