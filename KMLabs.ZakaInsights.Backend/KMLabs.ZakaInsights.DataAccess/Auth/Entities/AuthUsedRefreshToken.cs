namespace KMLabs.ZakaInsights.DataAccess.Auth.Entities
{
    /// <summary>Retains retired credential digests for replay detection and revocation.</summary>
    public sealed class AuthUsedRefreshToken
    {
        /// <summary>Gets or sets the digest of the retired credential.</summary>
        public string TokenHash { get; set; } = string.Empty;

        /// <summary>Gets or sets the Mobile sign-in that issued the credential.</summary>
        public Guid SessionId { get; set; }
    }
}
