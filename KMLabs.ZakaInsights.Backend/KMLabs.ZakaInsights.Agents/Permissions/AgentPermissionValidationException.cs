namespace KMLabs.ZakaInsights.Agents.Permissions
{
    /// <summary>Thrown when supplied agent permissions reference unknown keys or unsupported grants.</summary>
    public sealed class AgentPermissionValidationException : Exception
    {
        /// <summary>Initializes a new instance of the <see cref="AgentPermissionValidationException"/> class.</summary>
        /// <param name="message">The customer-facing validation message.</param>
        public AgentPermissionValidationException(string message)
            : base(message)
        {
        }
    }
}
