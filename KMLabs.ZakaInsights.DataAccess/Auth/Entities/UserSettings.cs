namespace KMLabs.ZakaInsights.DataAccess.Auth.Entities
{
    public sealed class UserSettings
    {
        public string UserId { get; set; } = string.Empty;

        public bool InternalTransferMatchingEnabled { get; set; } = true;

        public bool CrossBankTransferMatchingEnabled { get; set; } = true;

        public string? ProtectedDocumentPassword { get; set; }

        public string? DocumentPasswordResetCodeHash { get; set; }

        public DateTime? DocumentPasswordResetCodeExpiresAt { get; set; }

        public DateTime UpdatedAt { get; set; }

        public AuthUser User { get; set; } = null!;
    }
}
