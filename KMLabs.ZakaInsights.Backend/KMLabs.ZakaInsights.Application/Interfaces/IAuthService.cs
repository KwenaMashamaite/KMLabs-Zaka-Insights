using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DTOs.Auth;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Provides account authentication and profile operations.
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// Creates an account and sends an email verification code.
        /// </summary>
        /// <param name="request">The account details to register.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that completes when the account has been created.</returns>
        Task RegisterAsync(RegisterRequest request, CancellationToken ct = default);

        /// <summary>
        /// Verifies an email address using a verification code.
        /// </summary>
        /// <param name="request">The email and verification code.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>An access token for the verified account.</returns>
        Task<AuthTokenResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct = default);

        /// <summary>
        /// Verifies an email address using a verification code.
        /// </summary>
        /// <param name="request">The email and verification code.</param>
        /// <param name="client">The calling client whose access-token lifetime applies.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>An access token for the verified account.</returns>
        Task<AuthTokenResponse> VerifyEmailAsync(VerifyEmailRequest request, AuthClient client, CancellationToken ct);

        /// <summary>
        /// Signs in using an email address and password.
        /// </summary>
        /// <param name="request">The sign-in credentials.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A sign-in result requiring OTP verification or an access token when OTP is disabled.</returns>
        Task<AuthSignInResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);

        /// <summary>
        /// Signs in using an email address and password.
        /// </summary>
        /// <param name="request">The sign-in credentials.</param>
        /// <param name="client">The calling client whose access-token lifetime applies.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A sign-in result requiring OTP verification or an access token when OTP is disabled.</returns>
        Task<AuthSignInResponse> LoginAsync(LoginRequest request, AuthClient client, CancellationToken ct);

        /// <summary>
        /// Signs in using a Google identity token.
        /// </summary>
        /// <param name="request">The Google sign-in token.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A sign-in result requiring OTP verification or an access token when OTP is disabled.</returns>
        Task<AuthSignInResponse> GoogleLoginAsync(GoogleLoginRequest request, CancellationToken ct = default);

        /// <summary>
        /// Signs in using a Google identity token.
        /// </summary>
        /// <param name="request">The Google sign-in token.</param>
        /// <param name="client">The calling client whose access-token lifetime applies.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A sign-in result requiring OTP verification or an access token when OTP is disabled.</returns>
        Task<AuthSignInResponse> GoogleLoginAsync(GoogleLoginRequest request, AuthClient client, CancellationToken ct);

        /// <summary>
        /// Creates an account using a verified Google identity token.
        /// </summary>
        /// <param name="request">The Google registration token.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A sign-in result requiring OTP verification or an access token when OTP is disabled.</returns>
        Task<AuthSignInResponse> GoogleRegisterAsync(GoogleLoginRequest request, CancellationToken ct = default);

        /// <summary>
        /// Creates an account using a verified Google identity token.
        /// </summary>
        /// <param name="request">The Google registration token.</param>
        /// <param name="client">The calling client whose access-token lifetime applies.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A sign-in result requiring OTP verification or an access token when OTP is disabled.</returns>
        Task<AuthSignInResponse> GoogleRegisterAsync(GoogleLoginRequest request, AuthClient client, CancellationToken ct);

        /// <summary>
        /// Verifies the one-time password sent after a successful sign-in attempt.
        /// </summary>
        /// <param name="request">The sign-in challenge and verification code.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>An access token for the verified account.</returns>
        Task<AuthTokenResponse> VerifySignInOtpAsync(VerifySignInOtpRequest request, CancellationToken ct = default);

        /// <summary>
        /// Verifies the one-time password sent after a successful sign-in attempt.
        /// </summary>
        /// <param name="request">The sign-in challenge and verification code.</param>
        /// <param name="client">The calling client whose access-token lifetime applies.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>An access token for the verified account.</returns>
        Task<AuthTokenResponse> VerifySignInOtpAsync(VerifySignInOtpRequest request, AuthClient client, CancellationToken ct);

        /// <summary>
        /// Resends the one-time password for an active sign-in challenge.
        /// </summary>
        /// <param name="request">The active sign-in challenge.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The refreshed sign-in challenge details.</returns>
        Task<AuthSignInResponse> ResendSignInOtpAsync(ResendSignInOtpRequest request, CancellationToken ct = default);

        /// <summary>
        /// Sends a short-lived password reset code to an email/password account.
        /// </summary>
        /// <param name="request">The password reset request details.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that completes when the reset request has been processed.</returns>
        Task RequestPasswordResetAsync(RequestPasswordResetRequest request, CancellationToken ct = default);

        /// <summary>
        /// Resets an email/password account password using a valid reset code.
        /// </summary>
        /// <param name="request">The reset code and replacement password.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that completes when the password has been reset.</returns>
        Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);

        /// <summary>
        /// Gets the profile for a signed-in account.
        /// </summary>
        /// <param name="userId">The signed-in account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The account profile.</returns>
        Task<AuthProfile> GetProfileAsync(string userId, CancellationToken ct = default);

        /// <summary>
        /// Updates profile details for a signed-in account.
        /// </summary>
        /// <param name="userId">The signed-in account identifier.</param>
        /// <param name="request">The profile details to update.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The updated account profile.</returns>
        Task<AuthProfile> UpdateProfileAsync(string userId, UpdateProfileRequest request, CancellationToken ct = default);

        /// <summary>
        /// Ends a session represented by the supplied bearer token.
        /// </summary>
        /// <param name="accessToken">The bearer token to revoke.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that completes when the session has ended.</returns>
        Task LogoutAsync(string accessToken, CancellationToken ct = default);

        /// <summary>
        /// Replaces a valid access token with a new access token for the same account.
        /// </summary>
        /// <param name="accessToken">The active bearer token to replace.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The replacement access token and its expiry.</returns>
        Task<AuthTokenResponse> RefreshAccessTokenAsync(string accessToken, CancellationToken ct = default);

        /// <summary>
        /// Permanently deletes an account and all data owned by that account.
        /// </summary>
        /// <param name="userId">The signed-in account identifier.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>A task that completes when the account has been deleted.</returns>
        Task DeleteAccountAsync(string userId, CancellationToken ct = default);

        /// <summary>
        /// Validates a bearer token and returns the associated account profile.
        /// </summary>
        /// <param name="accessToken">The bearer token to validate.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        /// <returns>The account profile when the token is valid; otherwise <c>null</c>.</returns>
        Task<AuthProfile?> ValidateAccessTokenAsync(string accessToken, CancellationToken ct = default);

    }
}
