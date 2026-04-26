namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Creates and verifies short-lived verification codes.
    /// </summary>
    public interface IVerificationCodeService
    {
        /// <summary>
        /// Creates a verification code.
        /// </summary>
        /// <returns>The verification code.</returns>
        string CreateCode();

        /// <summary>
        /// Hashes a verification code for storage.
        /// </summary>
        /// <param name="code">The plain verification code.</param>
        /// <returns>The verification code hash.</returns>
        string Hash(string code);

        /// <summary>
        /// Verifies whether the supplied code matches the stored hash.
        /// </summary>
        /// <param name="code">The plain verification code.</param>
        /// <param name="hash">The stored verification code hash.</param>
        /// <returns><c>true</c> when the code is valid; otherwise <c>false</c>.</returns>
        bool Verify(string code, string hash);
    }
}
