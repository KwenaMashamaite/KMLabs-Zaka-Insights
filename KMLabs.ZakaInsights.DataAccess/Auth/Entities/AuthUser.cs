using KMLabs.ZakaInsights.DataAccess.Security;

namespace KMLabs.ZakaInsights.DataAccess.Auth.Entities
{
    public class AuthUser
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        [Encrypted]
        public string Name { get; set; } = string.Empty;

        [Encrypted]
        public string Surname { get; set; } = string.Empty;

        [Encrypted]
        public string Email { get; set; } = string.Empty;

        public string NormalizedEmail { get; set; } = string.Empty;

        public string? PasswordHash { get; set; }

        public bool EmailVerified { get; set; }

        public string? EmailVerificationCodeHash { get; set; }

        public DateTime? EmailVerificationCodeExpiresAt { get; set; }

        public string? SignInOtpCodeHash { get; set; }

        public DateTime? SignInOtpCodeExpiresAt { get; set; }

        public string? SignInOtpChallengeHash { get; set; }

        public string? PasswordResetCodeHash { get; set; }

        public DateTime? PasswordResetCodeExpiresAt { get; set; }

        public string? GoogleSubject { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public ICollection<AuthAccessToken> AccessTokens { get; set; } = new List<AuthAccessToken>();

        /// <summary>
        /// Gets or sets personal access tokens owned by the account.
        /// </summary>
        public ICollection<PersonalAccessToken> PersonalAccessTokens { get; set; } = new List<PersonalAccessToken>();

        public UserSettings? Settings { get; set; }
    }
}
