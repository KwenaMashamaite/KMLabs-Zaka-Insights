using KMLabs.ZakaInsights.DataAccess.Auth.Entities;

namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Hashes and verifies account passwords.
    /// </summary>
    public interface IAuthPasswordHasher
    {
        /// <summary>
        /// Creates a password hash for the supplied user.
        /// </summary>
        /// <param name="user">The user the password belongs to.</param>
        /// <param name="password">The plain-text password to hash.</param>
        /// <returns>The password hash.</returns>
        string HashPassword(AuthUser user, string password);

        /// <summary>
        /// Verifies whether the supplied password matches the stored hash.
        /// </summary>
        /// <param name="user">The user the password belongs to.</param>
        /// <param name="passwordHash">The stored password hash.</param>
        /// <param name="password">The plain-text password to verify.</param>
        /// <returns><c>true</c> when the password is valid; otherwise <c>false</c>.</returns>
        bool VerifyPassword(AuthUser user, string passwordHash, string password);
    }
}
