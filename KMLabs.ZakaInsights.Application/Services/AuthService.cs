using System.Security.Cryptography;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Auth;
using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Models;
using KMLabs.ZakaInsights.Application.Templates.Emails;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class AuthService : IAuthService
    {
        private readonly AuthDbContext _db;
        private readonly IDataDeletionService _dataDeletionService;
        private readonly IAuthPasswordHasher _passwordHasher;
        private readonly IVerificationCodeService _verificationCodeService;
        private readonly IEmailSender _emailSender;
        private readonly IRazorComponentRenderer _razorComponentRenderer;
        private readonly IGoogleTokenValidator _googleTokenValidator;
        private readonly AuthenticationOptions _authenticationOptions;
        private readonly ILogger<AuthService> _logger;

        /// <summary>
        /// Creates a new authentication service.
        /// </summary>
        /// <param name="db">The authentication data context.</param>
        /// <param name="dataDeletionService">The service that deletes account-owned data.</param>
        /// <param name="passwordHasher">The password hashing service.</param>
        /// <param name="verificationCodeService">The verification code service.</param>
        /// <param name="emailSender">The email sender.</param>
        /// <param name="razorComponentRenderer">The email template renderer.</param>
        /// <param name="googleTokenValidator">The Google identity token validator.</param>
        /// <param name="authenticationOptions">The authentication configuration.</param>
        /// <param name="logger">The logger used for authentication diagnostics.</param>
        public AuthService(
            AuthDbContext db,
            IDataDeletionService dataDeletionService,
            IAuthPasswordHasher passwordHasher,
            IVerificationCodeService verificationCodeService,
            IEmailSender emailSender,
            IRazorComponentRenderer razorComponentRenderer,
            IGoogleTokenValidator googleTokenValidator,
            IOptions<AuthenticationOptions> authenticationOptions,
            ILogger<AuthService> logger)
        {
            _db = db;
            _dataDeletionService = dataDeletionService;
            _passwordHasher = passwordHasher;
            _verificationCodeService = verificationCodeService;
            _emailSender = emailSender;
            _razorComponentRenderer = razorComponentRenderer;
            _googleTokenValidator = googleTokenValidator;
            _authenticationOptions = authenticationOptions.Value;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task RegisterAsync(RegisterRequest request, CancellationToken ct = default)
        {
            var email = NormalizeEmail(request.Email);
            var existing = await _db.Users.FirstOrDefaultAsync(user => user.NormalizedEmail == email, ct);

            if (existing != null)
            {
                throw new AuthConflictException("An account with this email already exists.");
            }

            var user = new AuthUser
            {
                Name = request.Name.Trim(),
                Surname = request.Surname.Trim(),
                Email = request.Email.Trim(),
                NormalizedEmail = email,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            await SetVerificationCodeAsync(user, ct);

            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("Registered account for {Email}.", user.Email);
        }

        /// <inheritdoc />
        public async Task<AuthTokenResponse> VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct = default)
        {
            var user = await FindByEmailAsync(request.Email, ct);
            if (user == null ||
                user.EmailVerificationCodeHash == null ||
                user.EmailVerificationCodeExpiresAt < DateTime.UtcNow ||
                !_verificationCodeService.Verify(request.Code, user.EmailVerificationCodeHash))
            {
                throw new AuthValidationException("The verification code is invalid or has expired.");
            }

            user.EmailVerified = true;
            user.EmailVerificationCodeHash = null;
            user.EmailVerificationCodeExpiresAt = null;
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            return await CreateTokenResponseAsync(user, ct);
        }

        /// <inheritdoc />
        public async Task<AuthSignInResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
        {
            var user = await FindByEmailAsync(request.Email, ct);
            if (user == null || string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                throw new AuthUnauthorizedException("Invalid email or password.");
            }

            if (!_passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
            {
                throw new AuthUnauthorizedException("Invalid email or password.");
            }

            if (!user.EmailVerified)
            {
                await SetVerificationCodeAsync(user, ct);
                await _db.SaveChangesAsync(ct);
                throw new AuthUnauthorizedException("Please verify your email before signing in. A new code has been sent.");
            }

            return await CreateSignInResponseAsync(user, ct);
        }

        /// <inheritdoc />
        public async Task<AuthSignInResponse> GoogleLoginAsync(GoogleLoginRequest request, CancellationToken ct = default)
        {
            var googleProfile = await _googleTokenValidator.ValidateAsync(request.IdToken, ct);
            if (googleProfile == null)
            {
                throw new AuthUnauthorizedException("Google sign-in could not be verified.");
            }

            var email = NormalizeEmail(googleProfile.Email);
            var user = await _db.Users.FirstOrDefaultAsync(
                item => item.NormalizedEmail == email && item.GoogleSubject == googleProfile.Subject,
                ct);

            if (user == null)
            {
                throw new AuthUnauthorizedException("No Google account was found for this sign-in.");
            }

            user.EmailVerified = true;
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            return new AuthSignInResponse(
                false,
                MaskEmail(user.Email),
                null,
                null,
                _authenticationOptions.VerificationCodeLength,
                await CreateTokenResponseAsync(user, ct));
        }

        /// <inheritdoc />
        public async Task<AuthSignInResponse> GoogleRegisterAsync(GoogleLoginRequest request, CancellationToken ct = default)
        {
            var googleProfile = await _googleTokenValidator.ValidateAsync(request.IdToken, ct);
            if (googleProfile == null)
            {
                throw new AuthUnauthorizedException("Google registration could not be verified.");
            }

            var email = NormalizeEmail(googleProfile.Email);
            var existing = await _db.Users.FirstOrDefaultAsync(item => item.NormalizedEmail == email, ct);
            if (existing != null)
            {
                throw new AuthConflictException("An account with this email already exists.");
            }

            var user = new AuthUser
            {
                Name = googleProfile.GivenName,
                Surname = googleProfile.FamilyName,
                Email = googleProfile.Email,
                NormalizedEmail = email,
                EmailVerified = true,
                GoogleSubject = googleProfile.Subject,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("Registered Google account for {Email}.", user.Email);
            return new AuthSignInResponse(
                false,
                MaskEmail(user.Email),
                null,
                null,
                _authenticationOptions.VerificationCodeLength,
                await CreateTokenResponseAsync(user, ct));
        }

        /// <inheritdoc />
        public async Task<AuthTokenResponse> VerifySignInOtpAsync(
            VerifySignInOtpRequest request,
            CancellationToken ct = default)
        {
            var user = await FindByOtpChallengeAsync(request.OtpChallengeId, ct);
            if (user == null ||
                user.SignInOtpChallengeHash == null ||
                user.SignInOtpCodeHash == null ||
                user.SignInOtpCodeExpiresAt < DateTime.UtcNow ||
                !_verificationCodeService.Verify(request.Code.Trim(), user.SignInOtpCodeHash))
            {
                throw new AuthValidationException("The sign-in code is invalid or has expired.");
            }

            user.SignInOtpCodeHash = null;
            user.SignInOtpCodeExpiresAt = null;
            user.SignInOtpChallengeHash = null;
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            return await CreateTokenResponseAsync(user, ct);
        }

        /// <inheritdoc />
        public async Task<AuthSignInResponse> ResendSignInOtpAsync(
            ResendSignInOtpRequest request,
            CancellationToken ct = default)
        {
            var user = await FindByOtpChallengeAsync(request.OtpChallengeId, ct);
            if (user == null ||
                user.SignInOtpChallengeHash == null ||
                user.SignInOtpCodeExpiresAt < DateTime.UtcNow)
            {
                throw new AuthValidationException("The sign-in challenge is invalid or has expired.");
            }

            await SetSignInOtpAsync(user, ct);
            await _db.SaveChangesAsync(ct);

            return new AuthSignInResponse(
                true,
                MaskEmail(user.Email),
                request.OtpChallengeId,
                user.SignInOtpCodeExpiresAt,
                _authenticationOptions.VerificationCodeLength,
                null);
        }

        /// <inheritdoc />
        public async Task RequestPasswordResetAsync(
            RequestPasswordResetRequest request,
            CancellationToken ct = default)
        {
            var user = await FindByEmailAsync(request.Email, ct);
            if (user == null)
            {
                throw new AuthValidationException("No account was found with this email address.");
            }

            if (string.IsNullOrWhiteSpace(user.PasswordHash))
            {
                throw new AuthValidationException("This account uses Google sign-in and does not have a password to reset.");
            }

            await SetPasswordResetCodeAsync(user, ct);
            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
        {
            var user = await FindByEmailAsync(request.Email, ct);
            if (user == null ||
                string.IsNullOrWhiteSpace(user.PasswordHash) ||
                user.PasswordResetCodeHash == null ||
                user.PasswordResetCodeExpiresAt < DateTime.UtcNow ||
                !_verificationCodeService.Verify(request.Code.Trim(), user.PasswordResetCodeHash))
            {
                throw new AuthValidationException("The reset code is invalid or has expired.");
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, request.Password);
            user.PasswordResetCodeHash = null;
            user.PasswordResetCodeExpiresAt = null;
            user.SignInOtpCodeHash = null;
            user.SignInOtpCodeExpiresAt = null;
            user.SignInOtpChallengeHash = null;
            user.UpdatedAt = DateTime.UtcNow;

            var activeTokens = await _db.AccessTokens
                .Where(token => token.UserId == user.Id && token.RevokedAt == null)
                .ToListAsync(ct);

            foreach (var token in activeTokens)
            {
                token.RevokedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync(ct);
            await SendPasswordResetConfirmationAsync(user, ct);
            _logger.LogInformation("Password reset completed for {Email}.", user.Email);
        }

        /// <inheritdoc />
        public async Task<AuthProfile> GetProfileAsync(string userId, CancellationToken ct = default)
        {
            var user = await FindByIdAsync(userId, ct);
            return ToProfile(user);
        }

        /// <inheritdoc />
        public async Task<AuthProfile> UpdateProfileAsync(
            string userId,
            UpdateProfileRequest request,
            CancellationToken ct = default)
        {
            var user = await FindByIdAsync(userId, ct);

            user.Name = request.Name.Trim();
            user.Surname = request.Surname.Trim();
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            return ToProfile(user);
        }

        /// <inheritdoc />
        public async Task LogoutAsync(string accessToken, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return;
            }

            var hash = TokenHasher.Hash(accessToken);
            var storedToken = await _db.AccessTokens.FirstOrDefaultAsync(item => item.TokenHash == hash, ct);
            if (storedToken == null)
            {
                return;
            }

            storedToken.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        /// <inheritdoc />
        public async Task DeleteAccountAsync(string userId, CancellationToken ct = default)
        {
            _ = await FindByIdAsync(userId, ct);
            await _dataDeletionService.DeleteUserDataAsync(userId, ct);
        }

        /// <inheritdoc />
        public async Task<AuthProfile?> ValidateAccessTokenAsync(string accessToken, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return null;
            }

            var tokenHash = TokenHasher.Hash(accessToken);
            var now = DateTime.UtcNow;

            var storedToken = await _db.AccessTokens
                .AsNoTracking()
                .Include(item => item.User)
                .FirstOrDefaultAsync(item =>
                    item.TokenHash == tokenHash &&
                    item.RevokedAt == null &&
                    item.ExpiresAt > now,
                    ct);

            return storedToken == null ? null : ToProfile(storedToken.User);
        }

        private async Task<AuthUser?> FindByEmailAsync(string email, CancellationToken ct)
        {
            return await _db.Users.FirstOrDefaultAsync(user => user.NormalizedEmail == NormalizeEmail(email), ct);
        }

        private async Task<AuthUser?> FindByOtpChallengeAsync(string otpChallengeId, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(otpChallengeId))
            {
                return null;
            }

            var challengeHash = TokenHasher.Hash(otpChallengeId.Trim());
            return await _db.Users.FirstOrDefaultAsync(user => user.SignInOtpChallengeHash == challengeHash, ct);
        }

        private async Task<AuthUser> FindByIdAsync(string userId, CancellationToken ct)
        {
            return await _db.Users.FirstOrDefaultAsync(user => user.Id == userId, ct)
                ?? throw new AuthUnauthorizedException("A signed-in user is required.");
        }

        private async Task SetVerificationCodeAsync(AuthUser user, CancellationToken ct)
        {
            var code = _verificationCodeService.CreateCode();
            user.EmailVerificationCodeHash = _verificationCodeService.Hash(code);
            user.EmailVerificationCodeExpiresAt = DateTime.UtcNow.AddMinutes(_authenticationOptions.VerificationCodeMinutes);
            var body = await RenderVerificationEmailAsync(user.Name, code);

            var message = new EmailMessage(
                user.Email,
                user.Name,
                "Verify your ZakaInsights account",
                body);

            await _emailSender.SendAsync(message, ct);
        }

        private async Task SetPasswordResetCodeAsync(AuthUser user, CancellationToken ct)
        {
            var code = _verificationCodeService.CreateCode();
            user.PasswordResetCodeHash = _verificationCodeService.Hash(code);
            user.PasswordResetCodeExpiresAt = DateTime.UtcNow.AddMinutes(_authenticationOptions.PasswordResetCodeMinutes);
            user.UpdatedAt = DateTime.UtcNow;

            var body = await RenderPasswordResetOtpEmailAsync(
                user.Name,
                code,
                _authenticationOptions.PasswordResetCodeMinutes);

            var message = new EmailMessage(
                user.Email,
                user.Name,
                "Reset your ZakaInsights password",
                body);

            await _emailSender.SendAsync(message, ct);
        }

        private async Task SendPasswordResetConfirmationAsync(AuthUser user, CancellationToken ct)
        {
            var body = await RenderPasswordResetConfirmationEmailAsync(user.Name);

            var message = new EmailMessage(
                user.Email,
                user.Name,
                "Your ZakaInsights password was reset",
                body);

            await _emailSender.SendAsync(message, ct);
        }

        private async Task<AuthSignInResponse> CreateSignInResponseAsync(
            AuthUser user,
            CancellationToken ct)
        {
            if (!_authenticationOptions.OtpVerificationEnabled)
            {
                return new AuthSignInResponse(
                false,
                MaskEmail(user.Email),
                null,
                null,
                _authenticationOptions.VerificationCodeLength,
                await CreateTokenResponseAsync(user, ct));
            }

            var otpChallengeId = CreateToken();
            await SetSignInOtpAsync(user, ct);
            user.SignInOtpChallengeHash = TokenHasher.Hash(otpChallengeId);
            await _db.SaveChangesAsync(ct);

            return new AuthSignInResponse(
                true,
                MaskEmail(user.Email),
                otpChallengeId,
                user.SignInOtpCodeExpiresAt,
                _authenticationOptions.VerificationCodeLength,
                null);
        }

        private async Task SetSignInOtpAsync(AuthUser user, CancellationToken ct)
        {
            var code = _verificationCodeService.CreateCode();
            user.SignInOtpCodeHash = _verificationCodeService.Hash(code);
            user.SignInOtpCodeExpiresAt = DateTime.UtcNow.AddMinutes(_authenticationOptions.VerificationCodeMinutes);
            user.UpdatedAt = DateTime.UtcNow;
            var body = await RenderSignInOtpEmailAsync(
                user.Name,
                code,
                _authenticationOptions.VerificationCodeMinutes);

            var message = new EmailMessage(
                user.Email,
                user.Name,
                "Your ZakaInsights sign-in code",
                body);

            await _emailSender.SendAsync(message, ct);
        }

        private Task<string> RenderVerificationEmailAsync(string name, string code)
        {
            return _razorComponentRenderer.RenderAsync<EmailVerification>(new Dictionary<string, object?>
            {
                [nameof(EmailVerification.Name)] = name,
                [nameof(EmailVerification.Code)] = code
            });
        }

        private Task<string> RenderSignInOtpEmailAsync(string name, string code, int expiresInMinutes)
        {
            return _razorComponentRenderer.RenderAsync<SignInOtp>(new Dictionary<string, object?>
            {
                [nameof(SignInOtp.Name)] = name,
                [nameof(SignInOtp.Code)] = code,
                [nameof(SignInOtp.ExpiresInMinutes)] = expiresInMinutes
            });
        }

        private Task<string> RenderPasswordResetOtpEmailAsync(string name, string code, int expiresInMinutes)
        {
            return _razorComponentRenderer.RenderAsync<PasswordResetOtp>(new Dictionary<string, object?>
            {
                [nameof(PasswordResetOtp.Name)] = name,
                [nameof(PasswordResetOtp.Code)] = code,
                [nameof(PasswordResetOtp.ExpiresInMinutes)] = expiresInMinutes
            });
        }

        private Task<string> RenderPasswordResetConfirmationEmailAsync(string name)
        {
            return _razorComponentRenderer.RenderAsync<PasswordResetConfirmation>(new Dictionary<string, object?>
            {
                [nameof(PasswordResetConfirmation.Name)] = name
            });
        }

        private async Task<AuthTokenResponse> CreateTokenResponseAsync(AuthUser user, CancellationToken ct)
        {
            var token = CreateToken();
            var expiresAt = DateTime.UtcNow.AddMinutes(_authenticationOptions.AccessTokenMinutes);

            _db.AccessTokens.Add(new AuthAccessToken
            {
                UserId = user.Id,
                TokenHash = TokenHasher.Hash(token),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = expiresAt
            });

            await _db.SaveChangesAsync(ct);

            return new AuthTokenResponse(token, expiresAt, ToProfile(user));
        }

        private static AuthProfile ToProfile(AuthUser user)
        {
            return new AuthProfile(user.Id, user.Name, user.Surname, user.Email, user.EmailVerified);
        }

        private static string CreateToken()
        {
            return Convert.ToBase64String(RandomNumberGenerator.GetBytes(64))
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private static string MaskEmail(string email)
        {
            var parts = email.Split('@', 2);
            if (parts.Length != 2)
            {
                return "***";
            }

            return $"{MaskEmailPart(parts[0])}@{parts[1]}";
        }

        private static string MaskEmailPart(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "***";
            }

            return value.Length switch
            {
                1 => $"{value[0]}***",
                2 => $"{value[0]}*",
                3 => $"{value[..2]}*",
                4 => $"{value[..2]}**",
                _ => $"{value[..2]}{new string('*', Math.Min(value.Length - 4, 8))}{value[^2..]}"
            };
        }

        private static string NormalizeEmail(string email)
        {
            return email.Trim().ToUpperInvariant();
        }
    }
}
