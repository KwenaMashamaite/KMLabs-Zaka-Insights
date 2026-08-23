using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record ResendSignInOtpRequest
    {
        [Required]
        public string OtpChallengeId { get; init; } = string.Empty;
    }
}
