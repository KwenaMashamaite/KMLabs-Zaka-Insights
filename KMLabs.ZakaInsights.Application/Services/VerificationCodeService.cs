using System.Security.Cryptography;
using System.Text;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Options;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class VerificationCodeService : IVerificationCodeService
    {
        private const string Digits = "0123456789";
        private readonly AuthenticationOptions _authenticationOptions;

        /// <summary>
        /// Creates a new verification code service.
        /// </summary>
        /// <param name="authenticationOptions">The authentication configuration.</param>
        public VerificationCodeService(IOptions<AuthenticationOptions> authenticationOptions)
        {
            _authenticationOptions = authenticationOptions.Value;
        }

        /// <inheritdoc />
        public string CreateCode()
        {
            var length = Math.Clamp(_authenticationOptions.VerificationCodeLength, 4, 10);
            var code = new char[length];

            for (var index = 0; index < code.Length; index++)
            {
                code[index] = Digits[RandomNumberGenerator.GetInt32(Digits.Length)];
            }

            return new string(code);
        }

        /// <inheritdoc />
        public string Hash(string code)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code));
            return Convert.ToHexString(bytes);
        }

        /// <inheritdoc />
        public bool Verify(string code, string hash)
        {
            return string.Equals(Hash(code), hash, StringComparison.OrdinalIgnoreCase);
        }
    }
}
