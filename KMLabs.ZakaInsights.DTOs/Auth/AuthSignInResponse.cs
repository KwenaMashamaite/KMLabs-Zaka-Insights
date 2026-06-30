namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record AuthSignInResponse(
        bool RequiresOtp,
        string MaskedEmail,
        string? OtpChallengeId,
        DateTime? OtpExpiresAt,
        int OtpCodeLength,
        AuthTokenResponse? Token);
}
