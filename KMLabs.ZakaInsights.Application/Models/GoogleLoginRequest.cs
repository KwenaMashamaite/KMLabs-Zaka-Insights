using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.Application.Models
{
    public sealed record GoogleLoginRequest
    {
        [Required]
        public string IdToken { get; init; } = string.Empty;
    }
}
