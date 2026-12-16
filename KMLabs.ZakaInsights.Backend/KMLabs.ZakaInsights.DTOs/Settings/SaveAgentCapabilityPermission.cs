namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>The grants to persist for one capability.</summary>
    public sealed class SaveAgentCapabilityPermission
    {
        /// <summary>Gets or sets the stable capability key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets the per-sub-area grants to persist.</summary>
        public IReadOnlyList<SaveAgentSubAreaPermission> SubAreas { get; set; } = [];
    }
}
