namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Sends account authentication messages.
    /// </summary>
    public interface IAuthEmailSender
    {
        /// <summary>
        /// Sends a verification code to the supplied email address.
        /// </summary>
        /// <param name="email">The email address that should receive the verification code.</param>
        /// <param name="name">The recipient name to use in the message.</param>
        /// <param name="code">The verification code to send.</param>
        /// <param name="ct">A token used to cancel the send operation.</param>
        /// <returns>A task that completes when the message has been sent.</returns>
        Task SendVerificationCodeAsync(string email, string name, string code, CancellationToken ct);
    }
}
