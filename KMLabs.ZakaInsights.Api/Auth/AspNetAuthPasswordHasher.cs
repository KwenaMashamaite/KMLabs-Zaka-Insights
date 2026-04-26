using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Auth.Entities;
using Microsoft.AspNetCore.Identity;

namespace KMLabs.ZakaInsights.Api.Auth
{
    public sealed class AspNetAuthPasswordHasher : IAuthPasswordHasher
    {
        private readonly PasswordHasher<AuthUser> _passwordHasher = new();

        public string HashPassword(AuthUser user, string password)
        {
            return _passwordHasher.HashPassword(user, password);
        }

        public bool VerifyPassword(AuthUser user, string passwordHash, string password)
        {
            return _passwordHasher.VerifyHashedPassword(user, passwordHash, password) !=
                PasswordVerificationResult.Failed;
        }
    }
}
