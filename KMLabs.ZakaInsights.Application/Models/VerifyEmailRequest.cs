using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record VerifyEmailRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; init; } = string.Empty;

        [Required]
        public string Code { get; init; } = string.Empty;
    }
}
