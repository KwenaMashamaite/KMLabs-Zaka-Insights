namespace KMLabs.ZakaInsights.DTOs.Auth
{
    /// <summary>The completed native sign-in or the existing OTP challenge.</summary>
    /// <param name="RequiresOtp">Whether proof of the emailed code is required.</param>
    /// <param name="MaskedEmail">Display address for the OTP destination.</param>
    /// <param name="OtpChallengeId">The opaque challenge identifier.</param>
    /// <param name="OtpExpiresAt">UTC expiry of the current OTP challenge.</param>
    /// <param name="OtpCodeLength">Length of the expected code.</param>
    /// <param name="Token">The completed session, absent while a code is required.</param>
    public sealed record MobileAuthSignInResponse(
        bool RequiresOtp,
        string MaskedEmail,
        string? OtpChallengeId,
        DateTime? OtpExpiresAt,
        int OtpCodeLength,
        MobileAuthTokenResponse? Token);
}
