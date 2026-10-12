namespace KMLabs.ZakaInsights.Domain.Settings
{
    /// <summary>
    /// Defines how long completed AI conversations remain available to a user.
    /// </summary>
    public enum ChatHistoryRetentionPeriod
    {
        /// <summary>Retains conversations until the user deletes them.</summary>
        Never,

        /// <summary>Retains conversations for twenty-four hours after their latest activity.</summary>
        TwentyFourHours,

        /// <summary>Retains conversations for seven days after their latest activity.</summary>
        OneWeek,

        /// <summary>Retains conversations for one calendar month after their latest activity.</summary>
        OneMonth
    }
}
