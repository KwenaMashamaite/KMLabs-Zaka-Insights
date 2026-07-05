using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record RequestPasswordResetRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; init; } = string.Empty;
    }
}
