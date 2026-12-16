namespace KMLabs.ZakaInsights.DataAccess.Auth.Entities
{
    /// <summary>A single Mobile sign-in with a rotating, independently expiring credential.</summary>
    public sealed class AuthRefreshSession
    {
        /// <summary>Gets or sets the stable identity for the sign-in.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the account that owns the sign-in.</summary>
        public string UserId { get; set; } = string.Empty;

        /// <summary>Gets or sets the account for this sign-in.</summary>
        public AuthUser User { get; set; } = null!;

        /// <summary>Gets or sets the digest of the current refresh credential.</summary>
        public string TokenHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the absolute UTC expiry for the sign-in.</summary>
        public DateTime ExpiresAt { get; set; }
    }
}
