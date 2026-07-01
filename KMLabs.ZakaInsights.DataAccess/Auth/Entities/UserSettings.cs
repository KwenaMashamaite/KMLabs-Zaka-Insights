namespace KMLabs.ZakaInsights.DataAccess.Auth.Entities
{
    public sealed class UserSettings
    {
        public string UserId { get; set; } = string.Empty;

        public bool InternalTransferMatchingEnabled { get; set; } = true;

        public bool CrossBankTransferMatchingEnabled { get; set; } = true;

        public DateTime UpdatedAt { get; set; }

        public AuthUser User { get; set; } = null!;
    }
}
