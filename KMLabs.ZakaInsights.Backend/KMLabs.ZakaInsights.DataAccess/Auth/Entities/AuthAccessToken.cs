namespace KMLabs.ZakaInsights.DataAccess.Auth.Entities
{
    public class AuthAccessToken
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public AuthUser User { get; set; } = null!;

        /// <summary>Gets or sets the owning native sign-in, if this is a Mobile bearer.</summary>
        public Guid? RefreshSessionId { get; set; }

        public string TokenHash { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime ExpiresAt { get; set; }

        public DateTime? RevokedAt { get; set; }
    }
}
