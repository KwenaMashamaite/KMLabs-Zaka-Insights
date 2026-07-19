using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Defines a new password for protected documents.
    /// </summary>
    public sealed record UpdateDocumentPasswordRequest
    {
        /// <summary>
        /// Gets the current password or one-time code used to authorize a password update.
        /// </summary>
        public string? CurrentPasswordOrOtp { get; init; }

        /// <summary>
        /// Gets the new document password.
        /// </summary>
        [Required]
        [MinLength(8)]
        public string Password { get; init; } = string.Empty;

        /// <summary>
        /// Gets the confirmation of the new document password.
        /// </summary>
        [Required]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; init; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether retained uploads should be reprotected with the new password.
        /// </summary>
        public bool ReprotectExistingDocuments { get; init; } = true;
    }
}
