namespace KMLabs.ZakaInsights.Application.Options
{
    public sealed class AuthenticationOptions
    {
        public const string SectionName = "Authentication";

        public int AccessTokenMinutes { get; set; }

        public int VerificationCodeMinutes { get; set; }

        public int VerificationCodeLength { get; set; }

        public int PasswordResetCodeMinutes { get; set; }

        public bool OtpVerificationEnabled { get; set; }
    }
}
