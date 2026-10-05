namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;

/// <summary>
/// Represents a benefit document that could not be recognised or parsed safely.
/// </summary>
public sealed class BenefitImportValidationException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BenefitImportValidationException"/> class.
    /// </summary>
    /// <param name="message">The customer-facing validation failure.</param>
    public BenefitImportValidationException(string message)
        : base(message)
    {
    }
}
