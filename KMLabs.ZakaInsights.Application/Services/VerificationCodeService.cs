using System.Security.Cryptography;
using System.Text;
using KMLabs.ZakaInsights.Application.Interfaces;

namespace KMLabs.ZakaInsights.Application.Services
{
    public sealed class VerificationCodeService : IVerificationCodeService
    {
        public string CreateCode()
        {
            return RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        }

        public string Hash(string code)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(code));
            return Convert.ToHexString(bytes);
        }

        public bool Verify(string code, string hash)
        {
            return string.Equals(Hash(code), hash, StringComparison.OrdinalIgnoreCase);
        }
    }
}
