namespace KMLabs.ZakaInsights.Web.Features.Auth.Models
{
    public sealed record VerifySignInOtpRequest(string OtpChallengeId, string Code);
}
