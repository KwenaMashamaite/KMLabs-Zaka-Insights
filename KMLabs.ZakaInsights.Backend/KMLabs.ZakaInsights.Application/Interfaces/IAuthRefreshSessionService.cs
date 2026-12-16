using KMLabs.ZakaInsights.DTOs.Auth;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>Manages the independently expiring refresh session for a native sign-in.</summary>
    public interface IAuthRefreshSessionService
    {
        /// <summary>Enables rotation for a newly authenticated native sign-in.</summary>
        /// <param name="token">A token freshly issued by the trusted sign-in workflow, never caller input.</param>
        /// <param name="ct">Stops work when the request is cancelled.</param>
        /// <returns>Credentials for the authenticated native session.</returns>
        Task<MobileAuthTokenResponse> StartAsync(AuthTokenResponse token, CancellationToken ct);

        /// <summary>Atomically renews the parent session and retires its prior credential.</summary>
        /// <param name="refreshToken">The current native refresh credential.</param>
        /// <param name="ct">Stops work when the request is cancelled.</param>
        /// <returns>Replacement access and refresh credentials.</returns>
        Task<MobileAuthTokenResponse> RotateAsync(string? refreshToken, CancellationToken ct);

        /// <summary>Ends a native sign-in; a credential spent by that sign-in can also revoke it.</summary>
        /// <param name="refreshToken">A refresh credential issued to that native session.</param>
        /// <param name="ct">Stops work when the request is cancelled.</param>
        Task RevokeAsync(string? refreshToken, CancellationToken ct);
    }
}
