namespace KMLabs.ZakaInsights.Domain.Financial
{
    /// <summary>
    /// Identifies whether a transfer rule links accounts at one provider or across providers.
    /// </summary>
    public enum TransferRuleType
    {
        /// <summary>The source and destination accounts belong to the same provider.</summary>
        InterAccount,

        /// <summary>The source and destination accounts belong to different providers.</summary>
        CrossBank
    }
}
