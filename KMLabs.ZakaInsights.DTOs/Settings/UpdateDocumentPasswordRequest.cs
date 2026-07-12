using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Settings
{
    /// <summary>
    /// Defines a new password for protected documents.
    /// </summary>
    public sealed record UpdateDocumentPasswordRequest
    {
        public string? CurrentPasswordOrOtp { get; init; }

        [Required]
        [MinLength(8)]
        public string Password { get; init; } = string.Empty;

        [Required]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; init; } = string.Empty;
    }
}
