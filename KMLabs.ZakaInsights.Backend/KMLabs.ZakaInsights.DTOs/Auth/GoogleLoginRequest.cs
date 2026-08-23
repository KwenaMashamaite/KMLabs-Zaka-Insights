using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record GoogleLoginRequest
    {
        [Required]
        public string IdToken { get; init; } = string.Empty;
    }
}
