using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record ResetPasswordRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; init; } = string.Empty;

        [Required]
        public string Code { get; init; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; init; } = string.Empty;
    }
}
