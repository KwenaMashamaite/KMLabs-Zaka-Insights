using KMLabs.ZakaInsights.Application.Models;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Validates Google sign-in tokens.
    /// </summary>
    public interface IGoogleTokenValidator
    {
        /// <summary>
        /// Validates the supplied Google identity token.
        /// </summary>
        /// <param name="idToken">The Google identity token.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The Google profile when the token is valid; otherwise <c>null</c>.</returns>
        Task<GoogleAuthProfile?> ValidateAsync(string idToken, CancellationToken ct = default);
    }
}
