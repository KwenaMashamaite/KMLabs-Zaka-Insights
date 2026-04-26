using System.Security.Claims;
using KMLabs.ZakaInsights.Api.Filters;
using KMLabs.ZakaInsights.Api.Models;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace KMLabs.ZakaInsights.Api.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [AuthExceptionFilter]
    public sealed class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct)
        {
            await _authService.RegisterAsync(request, ct);
            var result = ApiResponse<object>.SuccessResponse(
                "Account created. Check your email for the verification code.");

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail(VerifyEmailRequest request, CancellationToken ct)
        {
            var token = await _authService.VerifyEmailAsync(request, ct);
            var result = ApiResponse<AuthTokenResponse>.SuccessResponse("Email verified successfully.", token);

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
        {
            var token = await _authService.LoginAsync(request, ct);
            var result = ApiResponse<AuthTokenResponse>.SuccessResponse("Signed in successfully.", token);

            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("google")]
        public async Task<IActionResult> GoogleLogin(GoogleLoginRequest request, CancellationToken ct)
        {
            var token = await _authService.GoogleLoginAsync(request, ct);
            var result = ApiResponse<AuthTokenResponse>.SuccessResponse("Signed in successfully.", token);

            return Ok(result);
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile(CancellationToken ct)
        {
            var profile = await _authService.GetProfileAsync(GetCurrentUserId(), ct);
            var result = ApiResponse<AuthProfile>.SuccessResponse("Profile retrieved successfully.", profile);

            return Ok(result);
        }

        [Authorize]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile(UpdateProfileRequest request, CancellationToken ct)
        {
            var profile = await _authService.UpdateProfileAsync(GetCurrentUserId(), request, ct);
            var result = ApiResponse<AuthProfile>.SuccessResponse("Profile updated successfully.", profile);

            return Ok(result);
        }

        [Authorize]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout(CancellationToken ct)
        {
            await _authService.LogoutAsync(GetBearerToken(), ct);
            var result = ApiResponse<object>.SuccessResponse("Signed out successfully.");

            return Ok(result);
        }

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
