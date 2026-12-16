namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>An explicit grant or denial for one operation.</summary>
    public sealed class SaveAgentOperationPermission
    {
        /// <summary>Gets or sets the stable operation key.</summary>
        public string Key { get; set; } = string.Empty;

        /// <summary>Gets or sets whether the operation is allowed beneath its parent grant.</summary>
        public bool IsAllowed { get; set; }
    }
}
