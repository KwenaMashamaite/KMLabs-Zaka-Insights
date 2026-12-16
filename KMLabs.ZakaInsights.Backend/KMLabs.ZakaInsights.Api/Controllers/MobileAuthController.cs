using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    /// <summary>Authenticates native clients without changing the existing web contract.</summary>
    [ApiController]
    [Route("api/auth/mobile")]
    [AllowAnonymous]
    [AuthExceptionFilter]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public sealed class MobileAuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IAuthRefreshSessionService _refreshSessions;

        /// <summary>Creates the native authentication controller.</summary>
        /// <param name="authService">The existing sign-in and OTP service.</param>
        /// <param name="refreshSessions">The native refresh-session service.</param>
        public MobileAuthController(IAuthService authService, IAuthRefreshSessionService refreshSessions)
        {
            _authService = authService;
            _refreshSessions = refreshSessions;
        }

        /// <summary>Checks a password and starts a native session if no OTP is required.</summary>
        /// <param name="request">The email and password.</param>
        /// <param name="ct">Stops work when the client disconnects.</param>
        /// <returns>A native session or the existing OTP challenge.</returns>
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
        {
            var signIn = await _authService.LoginAsync(request, AuthClient.Mobile, ct);

            return await CompleteSignInAsync(signIn, "Signed in successfully.", ct);
        }

        /// <summary>Completes email verification and starts a native session.</summary>
        /// <param name="request">The email and verification code.</param>
        /// <param name="ct">Stops work when the client disconnects.</param>
        /// <returns>A native session for the verified account.</returns>
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken ct)
        {
            var access = await _authService.VerifyEmailAsync(request, AuthClient.Mobile, ct);
            var session = await _refreshSessions.StartAsync(access, ct);

            return Ok(ApiResponse<MobileAuthTokenResponse>.SuccessResponse("Email verified successfully.", session));
        }

        /// <summary>Checks a Google identity and starts a native session or an OTP challenge.</summary>
        /// <param name="request">The Google identity credential.</param>
        /// <param name="ct">Stops work when the client disconnects.</param>
        /// <returns>A native session or the existing OTP challenge.</returns>
        [HttpPost("google")]
        public async Task<IActionResult> GoogleLogin(GoogleLoginRequest request, CancellationToken ct)
        {
            var signIn = await _authService.GoogleLoginAsync(request, AuthClient.Mobile, ct);

            return await CompleteSignInAsync(signIn, "Signed in successfully.", ct);
        }

        /// <summary>Registers a Google account and starts a native session or an OTP challenge.</summary>
        /// <param name="request">The Google identity credential.</param>
        /// <param name="ct">Stops work when the client disconnects.</param>
        /// <returns>A native session or the existing OTP challenge.</returns>
        [HttpPost("google/register")]
        public async Task<IActionResult> GoogleRegister(GoogleLoginRequest request, CancellationToken ct)
        {
            var signIn = await _authService.GoogleRegisterAsync(request, AuthClient.Mobile, ct);

            return await CompleteSignInAsync(signIn, "Account created successfully.", ct);
        }

        /// <summary>Completes the sign-in challenge and starts a native session.</summary>
        /// <param name="request">The challenge identifier and emailed code.</param>
        /// <param name="ct">Stops work when the client disconnects.</param>
        /// <returns>A native session for the verified sign-in.</returns>
        [HttpPost("verify-sign-in-otp")]
        public async Task<IActionResult> VerifySignInOtp(VerifySignInOtpRequest request, CancellationToken ct)
        {
            var access = await _authService.VerifySignInOtpAsync(request, AuthClient.Mobile, ct);
            var session = await _refreshSessions.StartAsync(access, ct);

            return Ok(ApiResponse<MobileAuthTokenResponse>.SuccessResponse("Signed in successfully.", session));
        }

        /// <summary>Renews a native session using its refresh credential independently of its bearer.</summary>
        /// <param name="request">The credential stored securely on the device.</param>
        /// <param name="ct">Stops work when the client disconnects.</param>
        /// <returns>The replacement credentials for this account.</returns>
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh(RefreshTokenRequest request, CancellationToken ct)
        {
            var session = await _refreshSessions.RotateAsync(request.RefreshToken, ct);

            return Ok(ApiResponse<MobileAuthTokenResponse>.SuccessResponse("Session renewed successfully.", session));
        }

        /// <summary>Revokes a native sign-in, even when its short-lived bearer has expired.</summary>
        /// <param name="request">A refresh credential from the sign-in that is ending.</param>
        /// <param name="ct">Stops work when the client disconnects.</param>
        /// <returns>Confirmation that the request was processed.</returns>
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(RefreshTokenRequest request, CancellationToken ct)
        {
            await _refreshSessions.RevokeAsync(request.RefreshToken, ct);

            return Ok(ApiResponse<object>.SuccessResponse("Signed out successfully."));
        }

        private async Task<IActionResult> CompleteSignInAsync(
            AuthSignInResponse signIn,
            string successMessage,
            CancellationToken ct)
        {
            var token = signIn.Token is null
                ? null
                : await _refreshSessions.StartAsync(signIn.Token, ct);
            var result = new MobileAuthSignInResponse(signIn.RequiresOtp, signIn.MaskedEmail,
                signIn.OtpChallengeId, signIn.OtpExpiresAt, signIn.OtpCodeLength, token);

            return Ok(ApiResponse<MobileAuthSignInResponse>.SuccessResponse(
                signIn.RequiresOtp ? "Sign-in code sent." : successMessage, result));
        }
    }
}
