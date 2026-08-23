namespace KMLabs.ZakaInsights.DTOs.Auth;

/// <summary>
/// Returns a newly issued personal access token and its one-time secret.
/// </summary>
/// <param name="Token">The token metadata.</param>
/// <param name="Secret">The complete token secret that is shown only once.</param>
public sealed record IssuedPersonalAccessToken(
    PersonalAccessToken Token,
    string Secret);
