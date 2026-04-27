using System.Security.Cryptography;
using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DTOs.Auth;
using KMLabs.ZakaInsights.DTOs.Email;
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
        public async Task<AuthTokenResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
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

            return await CreateTokenResponseAsync(user, ct);
        }

        /// <inheritdoc />
        public async Task<AuthTokenResponse> GoogleLoginAsync(GoogleLoginRequest request, CancellationToken ct = default)
        {
            var googleProfile = await _googleTokenValidator.ValidateAsync(request.IdToken, ct);
            if (googleProfile == null)
            {
                throw new AuthUnauthorizedException("Google sign-in could not be verified.");
            }

            var email = NormalizeEmail(googleProfile.Email);
            var user = await _db.Users.FirstOrDefaultAsync(item => item.NormalizedEmail == email, ct);

            if (user == null)
            {
                user = new AuthUser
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
            }
            else
            {
                user.GoogleSubject ??= googleProfile.Subject;
                user.EmailVerified = true;
                user.UpdatedAt = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync(ct);

            return await CreateTokenResponseAsync(user, ct);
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

        private Task<string> RenderVerificationEmailAsync(string name, string code)
        {
            return _razorComponentRenderer.RenderAsync<EmailVerification>(new Dictionary<string, object?>
            {
                [nameof(EmailVerification.Name)] = name,
                [nameof(EmailVerification.Code)] = code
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

        private static string NormalizeEmail(string email)
        {
            return email.Trim().ToUpperInvariant();
        }
    }
}
