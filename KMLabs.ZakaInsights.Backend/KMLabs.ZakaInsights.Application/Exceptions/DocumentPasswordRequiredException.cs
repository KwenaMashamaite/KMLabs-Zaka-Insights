namespace KMLabs.ZakaInsights.Application.Exceptions
{
    /// <summary>
    /// Indicates that an operation cannot continue until the customer configures a document password.
    /// </summary>
    public sealed class DocumentPasswordRequiredException : InvalidOperationException
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DocumentPasswordRequiredException"/> class.
        /// </summary>
        public DocumentPasswordRequiredException()
            : base("Set a document password before uploading documents.")
        {
        }
    }
}
