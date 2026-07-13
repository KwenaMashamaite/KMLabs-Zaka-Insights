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

        /// <summary>Gets or sets the user's recurring delivery day override.</summary>
        public int? BudgetDocumentDeliveryDayOfMonth { get; set; }

        /// <summary>Gets or sets the user's local delivery time override.</summary>
        public TimeOnly? BudgetDocumentDeliveryTime { get; set; }

        /// <summary>Gets or sets the selected automated budget report attachment option.</summary>
        public int BudgetDocumentDeliveryReportSelection { get; set; }

        /// <summary>Gets or sets the closing timestamp of the last automatically delivered budget period.</summary>
        public DateTime? LastBudgetDocumentDeliveredPeriodEnd { get; set; }

        public DateTime UpdatedAt { get; set; }

        public AuthUser User { get; set; } = null!;
    }
}
