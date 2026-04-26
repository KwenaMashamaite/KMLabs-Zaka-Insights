using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record RegisterRequest
    {
        [Required]
        public string Name { get; init; } = string.Empty;

        [Required]
        public string Surname { get; init; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; init; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; init; } = string.Empty;
    }
}
