using System.Security.Claims;
using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>
    /// Handles account access, profile details, and session actions.
    /// </summary>
    [ApiController]
    [Route("api/auth")]
    [AuthExceptionFilter]
    public sealed class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        /// <summary>
        /// Creates a new authentication controller.
        /// </summary>
        /// <param name="authService">The service that manages account access.</param>
        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        /// <summary>
        /// Creates an account and sends an email verification code.
        /// </summary>
        /// <param name="request">The account details to register.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A confirmation that the verification code was sent.</returns>
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
        {
            await _authService.RegisterAsync(request, ct);
            var result = ApiResponse<object>.SuccessResponse(
                "Account created. Check your email for the verification code.");

            return Ok(result);
        }

        /// <summary>
        /// Verifies an email address with the code sent during registration.
        /// </summary>
        /// <param name="request">The email address and verification code.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>An access token for the verified account.</returns>
        [AllowAnonymous]
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken ct)
        {
            var token = await _authService.VerifyEmailAsync(request, ct);
            var result = ApiResponse<AuthTokenResponse>.SuccessResponse("Email verified successfully.", token);

            return Ok(result);
        }

        /// <summary>
        /// Signs in with an email address and password.
        /// </summary>
        /// <param name="request">The sign-in credentials.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A sign-in result. OTP verification is required when configured.</returns>
        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
        {
            var signIn = await _authService.LoginAsync(request, ct);
            var result = ApiResponse<AuthSignInResponse>.SuccessResponse(
                signIn.RequiresOtp ? "Sign-in code sent." : "Signed in successfully.",
                signIn);

            return Ok(result);
        }

        /// <summary>
        /// Signs in or creates an account with a Google identity token.
        /// </summary>
        /// <param name="request">The Google identity token returned by Google sign-in.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A sign-in result. OTP verification is required when configured.</returns>
        [AllowAnonymous]
        [HttpPost("google")]
        public async Task<IActionResult> GoogleLogin(GoogleLoginRequest request, CancellationToken ct)
        {
            var signIn = await _authService.GoogleLoginAsync(request, ct);
            var result = ApiResponse<AuthSignInResponse>.SuccessResponse(
                signIn.RequiresOtp ? "Sign-in code sent." : "Signed in successfully.",
                signIn);

            return Ok(result);
        }

        /// <summary>
        /// Creates an account with a Google identity token.
        /// </summary>
        /// <param name="request">The Google identity token returned by Google sign-up.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A sign-in result. OTP verification is required when configured.</returns>
        [AllowAnonymous]
        [HttpPost("google/register")]
        public async Task<IActionResult> GoogleRegister(GoogleLoginRequest request, CancellationToken ct)
        {
            var signIn = await _authService.GoogleRegisterAsync(request, ct);
            var result = ApiResponse<AuthSignInResponse>.SuccessResponse(
                signIn.RequiresOtp ? "Sign-in code sent." : "Account created successfully.",
                signIn);

            return Ok(result);
        }

        /// <summary>
        /// Verifies the OTP sent after a successful sign-in attempt.
        /// </summary>
        /// <param name="request">The sign-in challenge details and verification code.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>An access token for the verified sign-in.</returns>
        [AllowAnonymous]
        [HttpPost("verify-sign-in-otp")]
        public async Task<IActionResult> VerifySignInOtp(
            VerifySignInOtpRequest request,
            CancellationToken ct)
        {
            var token = await _authService.VerifySignInOtpAsync(request, ct);
            var result = ApiResponse<AuthTokenResponse>.SuccessResponse("Signed in successfully.", token);

            return Ok(result);
        }

        /// <summary>
        /// Resends the OTP for an active sign-in challenge.
        /// </summary>
        /// <param name="request">The active sign-in challenge to resend.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The refreshed sign-in challenge details.</returns>
        [AllowAnonymous]
        [HttpPost("resend-sign-in-otp")]
        public async Task<IActionResult> ResendSignInOtp(
            ResendSignInOtpRequest request,
            CancellationToken ct)
        {
            var signIn = await _authService.ResendSignInOtpAsync(request, ct);
            var result = ApiResponse<AuthSignInResponse>.SuccessResponse("Sign-in code sent.", signIn);

            return Ok(result);
        }

        /// <summary>
        /// Sends a password reset code to an email/password account.
        /// </summary>
        /// <param name="request">The email address requesting a password reset.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A generic confirmation that the request was processed.</returns>
        [AllowAnonymous]
        [HttpPost("password-reset/request")]
        public async Task<IActionResult> RequestPasswordReset(
            RequestPasswordResetRequest request,
            CancellationToken ct)
        {
            await _authService.RequestPasswordResetAsync(request, ct);
            var result = ApiResponse<object>.SuccessResponse("Reset code sent.");

            return Ok(result);
        }

        /// <summary>
        /// Resets an email/password account password using a valid reset code.
        /// </summary>
        /// <param name="request">The reset code and new password.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A confirmation that the password was reset.</returns>
        [AllowAnonymous]
        [HttpPost("password-reset/confirm")]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordRequest request,
            CancellationToken ct)
        {
            await _authService.ResetPasswordAsync(request, ct);
            var result = ApiResponse<object>.SuccessResponse("Password reset successfully.");

            return Ok(result);
        }

        /// <summary>
        /// Gets the signed-in user's profile.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The current profile details.</returns>
        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile(CancellationToken ct)
        {
            var profile = await _authService.GetProfileAsync(GetCurrentUserId(), ct);
            var result = ApiResponse<AuthProfile>.SuccessResponse("Profile retrieved successfully.", profile);

            return Ok(result);
        }

        /// <summary>
        /// Updates the signed-in user's profile.
        /// </summary>
        /// <param name="request">The profile details to save.</param>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The updated profile details.</returns>
        [Authorize]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request, CancellationToken ct)
        {
            var profile = await _authService.UpdateProfileAsync(GetCurrentUserId(), request, ct);
            var result = ApiResponse<AuthProfile>.SuccessResponse("Profile updated successfully.", profile);

            return Ok(result);
        }

        /// <summary>
        /// Signs out the current session.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A confirmation that the session was ended.</returns>
        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(CancellationToken ct)
        {
            await _authService.LogoutAsync(GetBearerToken(), ct);
            var result = ApiResponse<object>.SuccessResponse("Signed out successfully.");

            return Ok(result);
        }

        /// <summary>
        /// Replaces the current access token before it expires.
        /// </summary>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>The replacement access token.</returns>
        [Authorize]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(CancellationToken ct)
        {
            var token = await _authService.RefreshAccessTokenAsync(GetBearerToken(), ct);
            var result = ApiResponse<AuthTokenResponse>.SuccessResponse("Session refreshed successfully.", token);

            return Ok(result);
        }

        /// <summary>
        /// Permanently deletes the signed-in user's account.
        /// </summary>
        /// <remarks>
        /// This removes the account and all data associated with it.
        /// </remarks>
        /// <param name="ct">Stops the request when the client disconnects.</param>
        /// <returns>A confirmation that the account was deleted.</returns>
        [Authorize]
        [HttpDelete("account")]
        public async Task<IActionResult> DeleteAccount(CancellationToken ct)
        {
            await _authService.DeleteAccountAsync(GetCurrentUserId(), ct);
            var result = ApiResponse<object>.SuccessResponse("Account deleted successfully.");

            return Ok(result);
        }

        private string GetCurrentUserId()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new AuthUnauthorizedException("A signed-in user is required.");
        }

        private string GetBearerToken()
        {
            var header = Request.Headers.Authorization.ToString();
            return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? header["Bearer ".Length..].Trim()
                : string.Empty;
        }
    }
}
