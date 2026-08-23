namespace KMLabs.ZakaInsights.Domain.Providers
{
    public static class FinancialProviders
    {
        public const string CapitecKey = "capitec";
        public const string CapitecName = "Capitec";
        public const string CapitecDisplayName = "Capitec Bank";
        public const string DiscoveryKey = "discovery";
        public const string DiscoveryName = "Discovery";
        public const string DiscoveryDisplayName = "Discovery Bank";

        public static FinancialProvider Capitec { get; } = new(
            CapitecKey,
            CapitecName,
            CapitecDisplayName);

        public static FinancialProvider Discovery { get; } = new(
            DiscoveryKey,
            DiscoveryName,
            DiscoveryDisplayName);

        public static IReadOnlyList<FinancialProvider> All { get; } =
        [
            Capitec,
            Discovery
        ];

        public static FinancialProvider? Resolve(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            return All.FirstOrDefault(provider =>
                string.Equals(provider.Key, value, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(provider.Name, value, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(provider.DisplayName, value, StringComparison.OrdinalIgnoreCase));
        }
    }
}
