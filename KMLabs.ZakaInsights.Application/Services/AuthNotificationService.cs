using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Templates.Emails;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class AuthNotificationService : IAuthNotificationService
    {
        private readonly IEmailSender _emailSender;
        private readonly IRazorComponentRenderer _razorComponentRenderer;

        /// <summary>
        /// Creates a new authentication notification service.
        /// </summary>
        /// <param name="emailSender">The email sender.</param>
        /// <param name="razorComponentRenderer">The email template renderer.</param>
        public AuthNotificationService(
            IEmailSender emailSender,
            IRazorComponentRenderer razorComponentRenderer)
        {
            _emailSender = emailSender;
            _razorComponentRenderer = razorComponentRenderer;
        }

        /// <inheritdoc />
        public async Task SendEmailVerificationAsync(string email, string name, string code, CancellationToken ct = default)
        {
            var body = await _razorComponentRenderer.RenderAsync<EmailVerification>(new Dictionary<string, object?>
            {
                [nameof(EmailVerification.Name)] = name,
                [nameof(EmailVerification.Code)] = code
            });

            await _emailSender.SendAsync(new EmailMessage(
                email,
                name,
                "Verify your ZakaInsights account",
                body), ct);
        }

        /// <inheritdoc />
        public async Task SendSignInOtpAsync(
            string email,
            string name,
            string code,
            int expiresInMinutes,
            CancellationToken ct = default)
        {
            var body = await _razorComponentRenderer.RenderAsync<SignInOtp>(new Dictionary<string, object?>
            {
                [nameof(SignInOtp.Name)] = name,
                [nameof(SignInOtp.Code)] = code,
                [nameof(SignInOtp.ExpiresInMinutes)] = expiresInMinutes
            });

            await _emailSender.SendAsync(new EmailMessage(
                email,
                name,
                "Your ZakaInsights sign-in code",
                body), ct);
        }

        /// <inheritdoc />
        public async Task SendPasswordResetOtpAsync(
            string email,
            string name,
            string code,
            int expiresInMinutes,
            CancellationToken ct = default)
        {
            var body = await _razorComponentRenderer.RenderAsync<PasswordResetOtp>(new Dictionary<string, object?>
            {
                [nameof(PasswordResetOtp.Name)] = name,
                [nameof(PasswordResetOtp.Code)] = code,
                [nameof(PasswordResetOtp.ExpiresInMinutes)] = expiresInMinutes
            });

            await _emailSender.SendAsync(new EmailMessage(
                email,
                name,
                "Reset your ZakaInsights password",
                body), ct);
        }

        /// <inheritdoc />
        public async Task SendPasswordResetConfirmationAsync(
            string email,
            string name,
            CancellationToken ct = default)
        {
            var body = await _razorComponentRenderer.RenderAsync<PasswordResetConfirmation>(new Dictionary<string, object?>
            {
                [nameof(PasswordResetConfirmation.Name)] = name
            });

            await _emailSender.SendAsync(new EmailMessage(
                email,
                name,
                "Your ZakaInsights password was reset",
                body), ct);
        }

        /// <inheritdoc />
        public async Task SendDocumentPasswordResetOtpAsync(
            string email,
            string name,
            string code,
            int expiresInMinutes,
            CancellationToken ct = default)
        {
            var body = await _razorComponentRenderer.RenderAsync<DocumentPasswordResetOtp>(new Dictionary<string, object?>
            {
                [nameof(DocumentPasswordResetOtp.Name)] = name,
                [nameof(DocumentPasswordResetOtp.Code)] = code,
                [nameof(DocumentPasswordResetOtp.ExpiresInMinutes)] = expiresInMinutes
            });
            await _emailSender.SendAsync(new EmailMessage(
                email,
                name,
                "Reset your ZakaInsights document password",
                body), ct);
        }
    }
}
