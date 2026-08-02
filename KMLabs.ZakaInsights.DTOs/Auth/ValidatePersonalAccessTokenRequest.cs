namespace KMLabs.ZakaInsights.DTOs.Auth;

/// <summary>
/// Supplies a personal access token for validation by a trusted third party.
/// </summary>
/// <param name="Token">The complete personal access token secret supplied by the user.</param>
/// <param name="RequiredPermissions">The granular permission scopes required by the provider.</param>
public sealed record ValidatePersonalAccessTokenRequest(
    string Token,
    IReadOnlyList<PersonalAccessTokenPermission> RequiredPermissions);
