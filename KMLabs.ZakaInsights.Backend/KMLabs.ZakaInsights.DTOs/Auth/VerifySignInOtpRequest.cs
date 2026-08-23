using System.ComponentModel.DataAnnotations;

namespace KMLabs.ZakaInsights.DTOs.Auth
{
    public sealed record VerifySignInOtpRequest
    {
        [Required]
        public string OtpChallengeId { get; init; } = string.Empty;

        [Required]
        [StringLength(6, MinimumLength = 6)]
        public string Code { get; init; } = string.Empty;
    }
}
