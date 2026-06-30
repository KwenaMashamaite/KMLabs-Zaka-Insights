namespace KMLabs.ZakaInsights.Web.Features.Auth.Models
{
    public sealed record AuthSignInResponse(
        bool RequiresOtp,
        string MaskedEmail,
        string? OtpChallengeId,
        DateTime? OtpExpiresAt,
        int OtpCodeLength,
        AuthTokenResponse? Token);
}
