namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Sends user-facing notifications for authentication workflows.
    /// </summary>
    public interface IAuthNotificationService
    {
        /// <summary>
        /// Sends an email verification code to a newly registered user.
        /// </summary>
        /// <param name="email">The recipient email address.</param>
        /// <param name="name">The recipient display name.</param>
        /// <param name="code">The verification code.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task SendEmailVerificationAsync(string email, string name, string code, CancellationToken ct = default);

        /// <summary>
        /// Sends a sign-in one-time code to the user.
        /// </summary>
        /// <param name="email">The recipient email address.</param>
        /// <param name="name">The recipient display name.</param>
        /// <param name="code">The sign-in code.</param>
        /// <param name="expiresInMinutes">The number of minutes before the code expires.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task SendSignInOtpAsync(string email, string name, string code, int expiresInMinutes, CancellationToken ct = default);

        /// <summary>
        /// Sends a password reset one-time code to the user.
        /// </summary>
        /// <param name="email">The recipient email address.</param>
        /// <param name="name">The recipient display name.</param>
        /// <param name="code">The password reset code.</param>
        /// <param name="expiresInMinutes">The number of minutes before the code expires.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task SendPasswordResetOtpAsync(string email, string name, string code, int expiresInMinutes, CancellationToken ct = default);

        /// <summary>
        /// Sends a notification after a successful password reset.
        /// </summary>
        /// <param name="email">The recipient email address.</param>
        /// <param name="name">The recipient display name.</param>
        /// <param name="ct">A token used to cancel the request.</param>
        Task SendPasswordResetConfirmationAsync(string email, string name, CancellationToken ct = default);

        /// <summary>
        /// Sends a one-time code used to reset the user's document password.
        /// </summary>
        Task SendDocumentPasswordResetOtpAsync(
            string email,
            string name,
            string code,
            int expiresInMinutes,
            CancellationToken ct = default);
    }
}
