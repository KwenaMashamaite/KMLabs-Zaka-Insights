using KMLabs.ZakaInsights.Application.Exceptions;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Models;
using KMLabs.ZakaInsights.Application.Options;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Services;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using KMLabs.ZakaInsights.DTOs.Auth;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Services;

public sealed class AuthServiceTests
{
    private const string Email = "person@example.com";
    private const string NormalizedEmail = "PERSON@EXAMPLE.COM";
    private const string Password = "Password123!";
    private const string VerificationCode = "123456";
    private const string VerificationHash = "verification-hash";

    private SqliteConnection _connection = null!;
    private AuthDbContext _db = null!;
    private IDataDeletionService _dataDeletionService = null!;
    private IAuthPasswordHasher _passwordHasher = null!;
    private IVerificationCodeService _verificationCodeService = null!;
    private IAuthNotificationService _notificationService = null!;
    private IGoogleTokenValidator _googleTokenValidator = null!;
    private TestDataEncryptor _dataEncryptor = null!;
    private AuthService _service = null!;

    [SetUp]
    public async Task SetUp()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        await _connection.OpenAsync();
        _dataEncryptor = new TestDataEncryptor();
        _db = new AuthDbContext(
            new DbContextOptionsBuilder<AuthDbContext>()
                .UseSqlite(_connection)
                .Options,
            _dataEncryptor);
        await _db.Database.EnsureCreatedAsync();

        _dataDeletionService = Substitute.For<IDataDeletionService>();
        _passwordHasher = Substitute.For<IAuthPasswordHasher>();
        _verificationCodeService = Substitute.For<IVerificationCodeService>();
        _notificationService = Substitute.For<IAuthNotificationService>();
        _googleTokenValidator = Substitute.For<IGoogleTokenValidator>();

        _passwordHasher
            .HashPassword(Arg.Any<AuthUser>(), Arg.Any<string>())
            .Returns("password-hash");
        _verificationCodeService.CreateCode().Returns(VerificationCode);
        _verificationCodeService.Hash(VerificationCode).Returns(VerificationHash);
        _service = CreateService(otpVerificationEnabled: true);
    }

    [TearDown]
    public async Task TearDown()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }

    [Test]
    public async Task RegisterAsync_NormalizesDataHashesPasswordAndSendsVerificationCode()
    {
        var request = new RegisterRequest
        {
            Name = "  Jane ",
            Surname = " Doe  ",
            Email = $"  {Email} ",
            Password = Password
        };

        await _service.RegisterAsync(request);

        var user = await _db.Users.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.Name, Is.EqualTo("Jane"));
            Assert.That(user.Surname, Is.EqualTo("Doe"));
            Assert.That(user.Email, Is.EqualTo(Email));
            Assert.That(user.NormalizedEmail, Is.EqualTo(NormalizedEmail));
            Assert.That(user.PasswordHash, Is.EqualTo("password-hash"));
            Assert.That(user.EmailVerificationCodeHash, Is.EqualTo(VerificationHash));
            Assert.That(user.EmailVerificationCodeExpiresAt, Is.GreaterThan(DateTime.UtcNow));
        });
        _passwordHasher.Received(1).HashPassword(user, Password);
        await _notificationService.Received(1).SendEmailVerificationAsync(
            Email,
            "Jane",
            VerificationCode,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public void RegisterAsync_WhenEmailAlreadyExists_ThrowsConflict()
    {
        _db.Users.Add(CreateUser());
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<AuthConflictException>(
            () => _service.RegisterAsync(
                new RegisterRequest
                {
                    Name = "Jane",
                    Surname = "Doe",
                    Email = $" {Email.ToUpperInvariant()} ",
                    Password = Password
                }));

        Assert.That(exception!.Message, Is.EqualTo("An account with this email already exists."));
    }

    [Test]
    public async Task VerifyEmailAsync_WithValidCode_VerifiesUserAndCreatesToken()
    {
        var user = CreateUser(emailVerified: false);
        user.EmailVerificationCodeHash = VerificationHash;
        user.EmailVerificationCodeExpiresAt = DateTime.UtcNow.AddMinutes(5);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _verificationCodeService.Verify(VerificationCode, VerificationHash).Returns(true);

        var result = await _service.VerifyEmailAsync(
            new VerifyEmailRequest { Email = Email, Code = VerificationCode });

        Assert.Multiple(() =>
        {
            Assert.That(result.Profile.EmailVerified, Is.True);
            Assert.That(user.EmailVerificationCodeHash, Is.Null);
            Assert.That(user.EmailVerificationCodeExpiresAt, Is.Null);
            Assert.That(_db.AccessTokens.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public void VerifyEmailAsync_WithExpiredCode_ThrowsValidationError()
    {
        var user = CreateUser(emailVerified: false);
        user.EmailVerificationCodeHash = VerificationHash;
        user.EmailVerificationCodeExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        _db.Users.Add(user);
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<AuthValidationException>(
            () => _service.VerifyEmailAsync(
                new VerifyEmailRequest { Email = Email, Code = VerificationCode }));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The verification code is invalid or has expired."));
    }

    [Test]
    public void LoginAsync_WithInvalidPassword_ThrowsUnauthorized()
    {
        var user = CreateUser();
        _db.Users.Add(user);
        _db.SaveChanges();
        _passwordHasher.VerifyPassword(user, "password-hash", "wrong").Returns(false);

        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.LoginAsync(
                new LoginRequest { Email = Email, Password = "wrong" }));

        Assert.That(exception!.Message, Is.EqualTo("Invalid email or password."));
    }

    [Test]
    public async Task LoginAsync_WhenEmailIsUnverified_SendsNewVerificationCode()
    {
        var user = CreateUser(emailVerified: false);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _passwordHasher.VerifyPassword(user, "password-hash", Password).Returns(true);

        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.LoginAsync(
                new LoginRequest { Email = Email, Password = Password }));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Please verify your email before signing in. A new code has been sent."));
        await _notificationService.Received(1).SendEmailVerificationAsync(
            Email,
            "Jane",
            VerificationCode,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task LoginAsync_WhenOtpIsEnabled_CreatesChallengeAndSendsOtp()
    {
        var user = CreateUser();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _passwordHasher.VerifyPassword(user, "password-hash", Password).Returns(true);

        var result = await _service.LoginAsync(
            new LoginRequest { Email = Email, Password = Password });

        Assert.Multiple(() =>
        {
            Assert.That(result.RequiresOtp, Is.True);
            Assert.That(result.OtpChallengeId, Is.Not.Null.And.Not.Empty);
            Assert.That(result.MaskedEmail, Is.EqualTo("pe**on@example.com"));
            Assert.That(result.Token, Is.Null);
            Assert.That(user.SignInOtpChallengeHash, Is.EqualTo(TokenHasher.Hash(result.OtpChallengeId!)));
            Assert.That(user.SignInOtpCodeHash, Is.EqualTo(VerificationHash));
        });
        await _notificationService.Received(1).SendSignInOtpAsync(
            Email,
            "Jane",
            VerificationCode,
            10,
            Arg.Any<CancellationToken>());
    }

    [TestCase("a@example.com", "a***@example.com")]
    [TestCase("ab@example.com", "a*@example.com")]
    [TestCase("abc@example.com", "ab*@example.com")]
    [TestCase("abcd@example.com", "ab**@example.com")]
    [TestCase("abcde@example.com", "ab*de@example.com")]
    [TestCase("abcdefghijklmno@example.com", "ab********no@example.com")]
    public async Task LoginAsync_MasksEmailLocalPartWithoutExposingFullAddress(
        string email,
        string expectedMaskedEmail)
    {
        var user = CreateUser();
        user.Email = email;
        user.NormalizedEmail = email.ToUpperInvariant();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _passwordHasher.VerifyPassword(user, "password-hash", Password).Returns(true);

        var result = await _service.LoginAsync(
            new LoginRequest { Email = email, Password = Password });

        Assert.That(result.MaskedEmail, Is.EqualTo(expectedMaskedEmail));
    }

    [Test]
    public async Task LoginAsync_WhenOtpNotificationFails_DoesNotPersistChallenge()
    {
        var user = CreateUser();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _passwordHasher.VerifyPassword(user, "password-hash", Password).Returns(true);
        _notificationService.SendSignInOtpAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("Email delivery failed.")));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.LoginAsync(
                new LoginRequest { Email = Email, Password = Password }));
        await _db.Entry(user).ReloadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(user.SignInOtpChallengeHash, Is.Null);
            Assert.That(user.SignInOtpCodeHash, Is.Null);
            Assert.That(user.SignInOtpCodeExpiresAt, Is.Null);
            Assert.That(_db.AccessTokens.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task LoginAsync_WhenOtpIsDisabled_ReturnsAccessToken()
    {
        var user = CreateUser();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _passwordHasher.VerifyPassword(user, "password-hash", Password).Returns(true);
        _service = CreateService(otpVerificationEnabled: false);

        var result = await _service.LoginAsync(
            new LoginRequest { Email = Email, Password = Password });

        Assert.Multiple(() =>
        {
            Assert.That(result.RequiresOtp, Is.False);
            Assert.That(result.Token, Is.Not.Null);
            Assert.That(_db.AccessTokens.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task LoginAsync_WhenOtpDisabled_UsesClientSpecificAccessTokenLifetime()
    {
        var user = CreateUser();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _passwordHasher.VerifyPassword(user, "password-hash", Password).Returns(true);
        _service = CreateService(otpVerificationEnabled: false);
        var request = new LoginRequest { Email = Email, Password = Password };

        var legacy = (await _service.LoginAsync(request)).Token!;
        var mobile = (await _service.LoginAsync(request, AuthClient.Mobile, CancellationToken.None)).Token!;

        var legacyHash = TokenHasher.Hash(legacy.AccessToken);
        var mobileHash = TokenHasher.Hash(mobile.AccessToken);
        var storedLegacy = await _db.AccessTokens.SingleAsync(item => item.TokenHash == legacyHash);
        var storedMobile = await _db.AccessTokens.SingleAsync(item => item.TokenHash == mobileHash);
        Assert.Multiple(() =>
        {
            Assert.That(storedLegacy.ExpiresAt - storedLegacy.CreatedAt, Is.EqualTo(TimeSpan.FromMinutes(30)));
            Assert.That(storedLegacy.ExpiresAt, Is.EqualTo(legacy.ExpiresAt));
            Assert.That(storedMobile.ExpiresAt - storedMobile.CreatedAt, Is.EqualTo(TimeSpan.FromMinutes(2)));
            Assert.That(storedMobile.ExpiresAt, Is.EqualTo(mobile.ExpiresAt));
        });
    }

    [Test]
    public void GoogleLoginAsync_WithInvalidToken_ThrowsUnauthorized()
    {
        _googleTokenValidator.ValidateAsync("invalid", Arg.Any<CancellationToken>())
            .Returns((GoogleAuthProfile?)null);

        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.GoogleLoginAsync(new GoogleLoginRequest { IdToken = "invalid" }));

        Assert.That(exception!.Message, Is.EqualTo("Google sign-in could not be verified."));
    }

    [Test]
    public async Task GoogleRegisterAsync_CreatesVerifiedAccountAndToken()
    {
        var profile = new GoogleAuthProfile("google-subject", Email, "Jane", "Doe");
        _googleTokenValidator.ValidateAsync("valid", Arg.Any<CancellationToken>())
            .Returns(profile);

        var result = await _service.GoogleRegisterAsync(
            new GoogleLoginRequest { IdToken = "valid" });

        var user = await _db.Users.SingleAsync();
        Assert.Multiple(() =>
        {
            Assert.That(user.GoogleSubject, Is.EqualTo("google-subject"));
            Assert.That(user.EmailVerified, Is.True);
            Assert.That(user.PasswordHash, Is.Null);
            Assert.That(result.Token, Is.Not.Null);
        });
    }

    [Test]
    public void GoogleRegisterAsync_WhenEmailExists_ThrowsConflict()
    {
        _db.Users.Add(CreateUser());
        _db.SaveChanges();
        _googleTokenValidator.ValidateAsync("valid", Arg.Any<CancellationToken>())
            .Returns(new GoogleAuthProfile("subject", Email, "Jane", "Doe"));

        var exception = Assert.ThrowsAsync<AuthConflictException>(
            () => _service.GoogleRegisterAsync(new GoogleLoginRequest { IdToken = "valid" }));

        Assert.That(exception!.Message, Is.EqualTo("An account with this email already exists."));
    }

    [Test]
    public async Task VerifySignInOtpAsync_WithValidChallenge_ClearsChallengeAndCreatesToken()
    {
        const string challenge = "otp-challenge";
        var user = CreateUser();
        user.SignInOtpChallengeHash = TokenHasher.Hash(challenge);
        user.SignInOtpCodeHash = VerificationHash;
        user.SignInOtpCodeExpiresAt = DateTime.UtcNow.AddMinutes(5);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _verificationCodeService.Verify(VerificationCode, VerificationHash).Returns(true);

        var result = await _service.VerifySignInOtpAsync(
            new VerifySignInOtpRequest
            {
                OtpChallengeId = challenge,
                Code = $" {VerificationCode} "
            });

        Assert.Multiple(() =>
        {
            Assert.That(result.Profile.Id, Is.EqualTo(user.Id));
            Assert.That(user.SignInOtpChallengeHash, Is.Null);
            Assert.That(user.SignInOtpCodeHash, Is.Null);
            Assert.That(_db.AccessTokens.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task ResendSignInOtpAsync_WithActiveChallenge_SendsReplacementCode()
    {
        const string challenge = "otp-challenge";
        var user = CreateUser();
        user.SignInOtpChallengeHash = TokenHasher.Hash(challenge);
        user.SignInOtpCodeExpiresAt = DateTime.UtcNow.AddMinutes(2);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var result = await _service.ResendSignInOtpAsync(
            new ResendSignInOtpRequest { OtpChallengeId = challenge });

        Assert.Multiple(() =>
        {
            Assert.That(result.RequiresOtp, Is.True);
            Assert.That(result.OtpChallengeId, Is.EqualTo(challenge));
            Assert.That(user.SignInOtpCodeHash, Is.EqualTo(VerificationHash));
        });
        await _notificationService.Received(1).SendSignInOtpAsync(
            Email,
            "Jane",
            VerificationCode,
            10,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task RequestPasswordResetAsync_WithPasswordAccount_SavesAndSendsCode()
    {
        var user = CreateUser();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await _service.RequestPasswordResetAsync(
            new RequestPasswordResetRequest { Email = Email });

        Assert.Multiple(() =>
        {
            Assert.That(user.PasswordResetCodeHash, Is.EqualTo(VerificationHash));
            Assert.That(user.PasswordResetCodeExpiresAt, Is.GreaterThan(DateTime.UtcNow));
        });
        await _notificationService.Received(1).SendPasswordResetOtpAsync(
            Email,
            "Jane",
            VerificationCode,
            15,
            Arg.Any<CancellationToken>());
    }

    [Test]
    public void RequestPasswordResetAsync_ForGoogleAccount_ThrowsValidationError()
    {
        var user = CreateUser();
        user.PasswordHash = null;
        user.GoogleSubject = "subject";
        _db.Users.Add(user);
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<AuthValidationException>(
            () => _service.RequestPasswordResetAsync(
                new RequestPasswordResetRequest { Email = Email }));

        Assert.That(
            exception!.Message,
            Is.EqualTo("This account uses Google sign-in and does not have a password to reset."));
    }

    [Test]
    public async Task ResetPasswordAsync_WithValidCode_ChangesPasswordAndRevokesTokens()
    {
        var user = CreateUser();
        user.PasswordResetCodeHash = VerificationHash;
        user.PasswordResetCodeExpiresAt = DateTime.UtcNow.AddMinutes(5);
        user.AccessTokens.Add(
            new AuthAccessToken
            {
                TokenHash = TokenHasher.Hash("active-token"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            });
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _verificationCodeService.Verify(VerificationCode, VerificationHash).Returns(true);
        _passwordHasher.HashPassword(user, "NewPassword123!").Returns("new-password-hash");

        await _service.ResetPasswordAsync(
            new ResetPasswordRequest
            {
                Email = Email,
                Code = $" {VerificationCode} ",
                Password = "NewPassword123!"
            });

        Assert.Multiple(() =>
        {
            Assert.That(user.PasswordHash, Is.EqualTo("new-password-hash"));
            Assert.That(user.PasswordResetCodeHash, Is.Null);
            Assert.That(user.AccessTokens.Single().RevokedAt, Is.Not.Null);
        });
        await _notificationService.Received(1).SendPasswordResetConfirmationAsync(
            Email,
            "Jane",
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task GetAndUpdateProfileAsync_ReturnUserProfileAndTrimUpdates()
    {
        var user = CreateUser();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var original = await _service.GetProfileAsync(user.Id);
        var updated = await _service.UpdateProfileAsync(
            user.Id,
            new UpdateProfileRequest { Name = "  Janet ", Surname = " Smith " });

        Assert.Multiple(() =>
        {
            Assert.That(original.Name, Is.EqualTo("Jane"));
            Assert.That(updated.Name, Is.EqualTo("Janet"));
            Assert.That(updated.Surname, Is.EqualTo("Smith"));
        });
    }

    [Test]
    public void GetProfileAsync_WhenUserDoesNotExist_ThrowsUnauthorized()
    {
        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.GetProfileAsync("missing"));

        Assert.That(exception!.Message, Is.EqualTo("A signed-in user is required."));
    }

    [Test]
    public async Task LogoutAsync_WithActiveToken_RevokesToken()
    {
        var user = CreateUser();
        user.AccessTokens.Add(
            new AuthAccessToken
            {
                TokenHash = TokenHasher.Hash("access-token"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            });
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await _service.LogoutAsync("access-token");

        Assert.That(user.AccessTokens.Single().RevokedAt, Is.Not.Null);
    }

    [Test]
    public async Task RefreshAccessTokenAsync_WithActiveToken_RevokesOldAndCreatesNewToken()
    {
        var user = CreateUser();
        var oldToken = new AuthAccessToken
        {
            TokenHash = TokenHasher.Hash("access-token"),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMinutes(30)
        };
        user.AccessTokens.Add(oldToken);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var result = await _service.RefreshAccessTokenAsync("access-token");

        Assert.Multiple(() =>
        {
            Assert.That(oldToken.RevokedAt, Is.Not.Null);
            Assert.That(result.AccessToken, Is.Not.EqualTo("access-token"));
            Assert.That(_db.AccessTokens.Count(), Is.EqualTo(2));
        });
    }

    [Test]
    public void RefreshAccessTokenAsync_WithExpiredToken_ThrowsUnauthorized()
    {
        var user = CreateUser();
        user.AccessTokens.Add(
            new AuthAccessToken
            {
                TokenHash = TokenHasher.Hash("expired-token"),
                CreatedAt = DateTime.UtcNow.AddHours(-2),
                ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
            });
        _db.Users.Add(user);
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.RefreshAccessTokenAsync("expired-token"));

        Assert.That(
            exception!.Message,
            Is.EqualTo("Your session has expired. Sign in again to continue."));
    }

    [Test]
    public async Task ValidateAccessTokenAsync_ReturnsProfileOnlyForActiveToken()
    {
        var user = CreateUser();
        user.AccessTokens.Add(
            new AuthAccessToken
            {
                TokenHash = TokenHasher.Hash("active-token"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            });
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var valid = await _service.ValidateAccessTokenAsync("active-token");
        var missing = await _service.ValidateAccessTokenAsync("missing-token");
        var blank = await _service.ValidateAccessTokenAsync(" ");

        Assert.Multiple(() =>
        {
            Assert.That(valid?.Id, Is.EqualTo(user.Id));
            Assert.That(missing, Is.Null);
            Assert.That(blank, Is.Null);
        });
    }

    [Test]
    public async Task DeleteAccountAsync_WithExistingUser_DelegatesOwnedDataDeletion()
    {
        var user = CreateUser();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        using var cancellationSource = new CancellationTokenSource();

        await _service.DeleteAccountAsync(user.Id, cancellationSource.Token);

        await _dataDeletionService.Received(1).DeleteUserDataAsync(
            user.Id,
            cancellationSource.Token);
    }

    [Test]
    public void RegisterAsync_WhenVerificationNotificationFails_DoesNotPersistAccount()
    {
        _notificationService.SendEmailVerificationAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("Email delivery failed.")));

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RegisterAsync(
                new RegisterRequest
                {
                    Name = "Jane",
                    Surname = "Doe",
                    Email = Email,
                    Password = Password
                }));

        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Email delivery failed."));
            Assert.That(_db.Users.Count(), Is.Zero);
        });
    }

    [Test]
    public void VerifyEmailAsync_WhenAccountDoesNotExist_ThrowsValidationError()
    {
        var exception = Assert.ThrowsAsync<AuthValidationException>(
            () => _service.VerifyEmailAsync(
                new VerifyEmailRequest { Email = Email, Code = VerificationCode }));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The verification code is invalid or has expired."));
    }

    [Test]
    public async Task VerifyEmailAsync_WithIncorrectCode_DoesNotVerifyOrCreateToken()
    {
        var user = CreateUser(emailVerified: false);
        user.EmailVerificationCodeHash = VerificationHash;
        user.EmailVerificationCodeExpiresAt = DateTime.UtcNow.AddMinutes(5);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _verificationCodeService.Verify("wrong", VerificationHash).Returns(false);

        Assert.ThrowsAsync<AuthValidationException>(
            () => _service.VerifyEmailAsync(
                new VerifyEmailRequest { Email = Email, Code = "wrong" }));

        Assert.Multiple(() =>
        {
            Assert.That(user.EmailVerified, Is.False);
            Assert.That(user.EmailVerificationCodeHash, Is.EqualTo(VerificationHash));
            Assert.That(_db.AccessTokens.Count(), Is.Zero);
        });
    }

    [Test]
    public void LoginAsync_WhenAccountDoesNotExist_ThrowsUnauthorized()
    {
        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.LoginAsync(
                new LoginRequest { Email = Email, Password = Password }));

        Assert.That(exception!.Message, Is.EqualTo("Invalid email or password."));
    }

    [Test]
    public void LoginAsync_ForGoogleOnlyAccount_ThrowsUnauthorizedWithoutHashVerification()
    {
        var user = CreateUser();
        user.PasswordHash = null;
        user.GoogleSubject = "google-subject";
        _db.Users.Add(user);
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.LoginAsync(
                new LoginRequest { Email = Email, Password = Password }));

        Assert.That(exception!.Message, Is.EqualTo("Invalid email or password."));
        _passwordHasher.DidNotReceive().VerifyPassword(
            Arg.Any<AuthUser>(),
            Arg.Any<string>(),
            Arg.Any<string>());
    }

    [Test]
    public async Task GoogleLoginAsync_WithMatchingAccount_VerifiesEmailAndCreatesToken()
    {
        var user = CreateUser(emailVerified: false);
        user.GoogleSubject = "google-subject";
        user.PasswordHash = null;
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _googleTokenValidator.ValidateAsync("valid", Arg.Any<CancellationToken>())
            .Returns(new GoogleAuthProfile("google-subject", Email, "Jane", "Doe"));

        var result = await _service.GoogleLoginAsync(
            new GoogleLoginRequest { IdToken = "valid" });

        Assert.Multiple(() =>
        {
            Assert.That(result.RequiresOtp, Is.False);
            Assert.That(result.Token, Is.Not.Null);
            Assert.That(result.Token!.Profile.Id, Is.EqualTo(user.Id));
            Assert.That(user.EmailVerified, Is.True);
            Assert.That(_db.AccessTokens.Count(), Is.EqualTo(1));
        });
    }

    [Test]
    public void GoogleLoginAsync_WhenProfileHasNoMatchingAccount_ThrowsUnauthorized()
    {
        _googleTokenValidator.ValidateAsync("valid", Arg.Any<CancellationToken>())
            .Returns(new GoogleAuthProfile("unknown-subject", Email, "Jane", "Doe"));

        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.GoogleLoginAsync(new GoogleLoginRequest { IdToken = "valid" }));

        Assert.That(exception!.Message, Is.EqualTo("No Google account was found for this sign-in."));
    }

    [Test]
    public void GoogleLoginAsync_WhenSubjectDoesNotMatchEmailAccount_ThrowsUnauthorized()
    {
        var user = CreateUser();
        user.GoogleSubject = "stored-subject";
        _db.Users.Add(user);
        _db.SaveChanges();
        _googleTokenValidator.ValidateAsync("valid", Arg.Any<CancellationToken>())
            .Returns(new GoogleAuthProfile("different-subject", Email, "Jane", "Doe"));

        Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.GoogleLoginAsync(new GoogleLoginRequest { IdToken = "valid" }));
    }

    [Test]
    public void GoogleRegisterAsync_WithInvalidToken_ThrowsUnauthorized()
    {
        _googleTokenValidator.ValidateAsync("invalid", Arg.Any<CancellationToken>())
            .Returns((GoogleAuthProfile?)null);

        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.GoogleRegisterAsync(new GoogleLoginRequest { IdToken = "invalid" }));

        Assert.That(exception!.Message, Is.EqualTo("Google registration could not be verified."));
    }

    [Test]
    public void VerifySignInOtpAsync_WithBlankChallenge_ThrowsValidationError()
    {
        var exception = Assert.ThrowsAsync<AuthValidationException>(
            () => _service.VerifySignInOtpAsync(
                new VerifySignInOtpRequest
                {
                    OtpChallengeId = " ",
                    Code = VerificationCode
                }));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The sign-in code is invalid or has expired."));
    }

    [Test]
    public async Task VerifySignInOtpAsync_WithExpiredCode_DoesNotClearChallenge()
    {
        const string challenge = "otp-challenge";
        var user = CreateUser();
        user.SignInOtpChallengeHash = TokenHasher.Hash(challenge);
        user.SignInOtpCodeHash = VerificationHash;
        user.SignInOtpCodeExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        Assert.ThrowsAsync<AuthValidationException>(
            () => _service.VerifySignInOtpAsync(
                new VerifySignInOtpRequest
                {
                    OtpChallengeId = challenge,
                    Code = VerificationCode
                }));

        Assert.Multiple(() =>
        {
            Assert.That(user.SignInOtpChallengeHash, Is.Not.Null);
            Assert.That(user.SignInOtpCodeHash, Is.EqualTo(VerificationHash));
            Assert.That(_db.AccessTokens.Count(), Is.Zero);
        });
    }

    [Test]
    public async Task VerifySignInOtpAsync_WithIncorrectCode_DoesNotCreateToken()
    {
        const string challenge = "otp-challenge";
        var user = CreateUser();
        user.SignInOtpChallengeHash = TokenHasher.Hash(challenge);
        user.SignInOtpCodeHash = VerificationHash;
        user.SignInOtpCodeExpiresAt = DateTime.UtcNow.AddMinutes(5);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _verificationCodeService.Verify("wrong", VerificationHash).Returns(false);

        Assert.ThrowsAsync<AuthValidationException>(
            () => _service.VerifySignInOtpAsync(
                new VerifySignInOtpRequest
                {
                    OtpChallengeId = challenge,
                    Code = "wrong"
                }));

        Assert.That(_db.AccessTokens.Count(), Is.Zero);
    }

    [Test]
    public void ResendSignInOtpAsync_WithExpiredChallenge_ThrowsValidationError()
    {
        const string challenge = "otp-challenge";
        var user = CreateUser();
        user.SignInOtpChallengeHash = TokenHasher.Hash(challenge);
        user.SignInOtpCodeExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        _db.Users.Add(user);
        _db.SaveChanges();

        var exception = Assert.ThrowsAsync<AuthValidationException>(
            () => _service.ResendSignInOtpAsync(
                new ResendSignInOtpRequest { OtpChallengeId = challenge }));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The sign-in challenge is invalid or has expired."));
    }

    [Test]
    public void ResendSignInOtpAsync_WithUnknownChallenge_ThrowsValidationError()
    {
        Assert.ThrowsAsync<AuthValidationException>(
            () => _service.ResendSignInOtpAsync(
                new ResendSignInOtpRequest { OtpChallengeId = "unknown" }));
    }

    [Test]
    public void RequestPasswordResetAsync_WhenAccountDoesNotExist_ThrowsValidationError()
    {
        var exception = Assert.ThrowsAsync<AuthValidationException>(
            () => _service.RequestPasswordResetAsync(
                new RequestPasswordResetRequest { Email = Email }));

        Assert.That(
            exception!.Message,
            Is.EqualTo("No account was found with this email address."));
    }

    [Test]
    public async Task RequestPasswordResetAsync_WhenNotificationFails_DoesNotPersistResetCode()
    {
        var user = CreateUser();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _notificationService.SendPasswordResetOtpAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new InvalidOperationException("Email delivery failed.")));

        Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.RequestPasswordResetAsync(
                new RequestPasswordResetRequest { Email = Email }));
        await _db.Entry(user).ReloadAsync();

        Assert.Multiple(() =>
        {
            Assert.That(user.PasswordResetCodeHash, Is.Null);
            Assert.That(user.PasswordResetCodeExpiresAt, Is.Null);
        });
    }

    [Test]
    public async Task ResetPasswordAsync_WithExpiredCode_DoesNotChangePasswordOrRevokeTokens()
    {
        var user = CreateUser();
        user.PasswordResetCodeHash = VerificationHash;
        user.PasswordResetCodeExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        user.AccessTokens.Add(
            new AuthAccessToken
            {
                TokenHash = TokenHasher.Hash("active-token"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            });
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        Assert.ThrowsAsync<AuthValidationException>(
            () => _service.ResetPasswordAsync(
                new ResetPasswordRequest
                {
                    Email = Email,
                    Code = VerificationCode,
                    Password = "NewPassword123!"
                }));

        Assert.Multiple(() =>
        {
            Assert.That(user.PasswordHash, Is.EqualTo("password-hash"));
            Assert.That(user.AccessTokens.Single().RevokedAt, Is.Null);
        });
    }

    [Test]
    public async Task ResetPasswordAsync_WithIncorrectCode_DoesNotHashNewPassword()
    {
        var user = CreateUser();
        user.PasswordResetCodeHash = VerificationHash;
        user.PasswordResetCodeExpiresAt = DateTime.UtcNow.AddMinutes(5);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        _verificationCodeService.Verify("wrong", VerificationHash).Returns(false);

        Assert.ThrowsAsync<AuthValidationException>(
            () => _service.ResetPasswordAsync(
                new ResetPasswordRequest
                {
                    Email = Email,
                    Code = "wrong",
                    Password = "NewPassword123!"
                }));

        _passwordHasher.DidNotReceive().HashPassword(user, "NewPassword123!");
    }

    [Test]
    public void UpdateProfileAsync_WhenUserDoesNotExist_ThrowsUnauthorized()
    {
        Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.UpdateProfileAsync(
                "missing",
                new UpdateProfileRequest { Name = "Jane", Surname = "Doe" }));
    }

    [Test]
    public async Task LogoutAsync_WithBlankOrUnknownToken_DoesNotRevokeActiveTokens()
    {
        var user = CreateUser();
        user.AccessTokens.Add(
            new AuthAccessToken
            {
                TokenHash = TokenHasher.Hash("active-token"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30)
            });
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        await _service.LogoutAsync(" ");
        await _service.LogoutAsync("unknown-token");

        Assert.That(user.AccessTokens.Single().RevokedAt, Is.Null);
    }

    [Test]
    public void RefreshAccessTokenAsync_WithBlankToken_ThrowsUnauthorized()
    {
        var exception = Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.RefreshAccessTokenAsync(" "));

        Assert.That(exception!.Message, Is.EqualTo("A signed-in user is required."));
    }

    [Test]
    public void RefreshAccessTokenAsync_WithRevokedToken_ThrowsUnauthorized()
    {
        var user = CreateUser();
        user.AccessTokens.Add(
            new AuthAccessToken
            {
                TokenHash = TokenHasher.Hash("revoked-token"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                RevokedAt = DateTime.UtcNow
            });
        _db.Users.Add(user);
        _db.SaveChanges();

        Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.RefreshAccessTokenAsync("revoked-token"));
    }

    [Test]
    public async Task ValidateAccessTokenAsync_ReturnsNullForExpiredAndRevokedTokens()
    {
        var user = CreateUser();
        user.AccessTokens.Add(
            new AuthAccessToken
            {
                TokenHash = TokenHasher.Hash("expired-token"),
                CreatedAt = DateTime.UtcNow.AddHours(-2),
                ExpiresAt = DateTime.UtcNow.AddMinutes(-1)
            });
        user.AccessTokens.Add(
            new AuthAccessToken
            {
                TokenHash = TokenHasher.Hash("revoked-token"),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddMinutes(30),
                RevokedAt = DateTime.UtcNow
            });
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var expired = await _service.ValidateAccessTokenAsync("expired-token");
        var revoked = await _service.ValidateAccessTokenAsync("revoked-token");

        Assert.Multiple(() =>
        {
            Assert.That(expired, Is.Null);
            Assert.That(revoked, Is.Null);
        });
    }

    [Test]
    public void DeleteAccountAsync_WhenUserDoesNotExist_DoesNotInvokeDeletion()
    {
        Assert.ThrowsAsync<AuthUnauthorizedException>(
            () => _service.DeleteAccountAsync("missing"));

        _dataDeletionService.DidNotReceive().DeleteUserDataAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public void RegisterAsync_WithCancelledToken_PropagatesCancellationWithoutSideEffects()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(
            () => _service.RegisterAsync(
                new RegisterRequest
                {
                    Name = "Jane",
                    Surname = "Doe",
                    Email = Email,
                    Password = Password
                },
                cancellationSource.Token));

        Assert.That(_db.Users.Count(), Is.Zero);
    }

    private AuthService CreateService(bool otpVerificationEnabled) =>
        new(
            _db,
            _dataDeletionService,
            _passwordHasher,
            _verificationCodeService,
            _notificationService,
            _googleTokenValidator,
            Microsoft.Extensions.Options.Options.Create(
                new AuthenticationOptions
                {
                    AccessTokenMinutes = 30,
                    VerificationCodeMinutes = 10,
                    VerificationCodeLength = 6,
                    PasswordResetCodeMinutes = 15,
                    OtpVerificationEnabled = otpVerificationEnabled
                }),
            NullLogger<AuthService>.Instance,
            _dataEncryptor);

    private static AuthUser CreateUser(bool emailVerified = true) =>
        new()
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = "Jane",
            Surname = "Doe",
            Email = Email,
            NormalizedEmail = NormalizedEmail,
            PasswordHash = "password-hash",
            EmailVerified = emailVerified,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
}
