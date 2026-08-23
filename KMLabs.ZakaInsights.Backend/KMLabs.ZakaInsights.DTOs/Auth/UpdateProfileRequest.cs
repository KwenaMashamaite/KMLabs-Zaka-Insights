using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record UpdateProfileRequest
    {
        [Required]
        public string Name { get; init; } = string.Empty;

        [Required]
        public string Surname { get; init; } = string.Empty;
    }
}
