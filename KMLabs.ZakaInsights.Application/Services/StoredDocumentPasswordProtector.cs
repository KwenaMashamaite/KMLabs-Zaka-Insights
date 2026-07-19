using KMLabs.ZakaInsights.Application.Interfaces;
using Microsoft.AspNetCore.DataProtection;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    internal sealed class StoredDocumentPasswordProtector : IStoredDocumentPasswordProtector
    {
        private readonly IDataProtector _protector;

        /// <summary>
        /// Initializes a new instance of the <see cref="StoredDocumentPasswordProtector"/> class.
        /// </summary>
        /// <param name="dataProtectionProvider">The application data-protection provider.</param>
        public StoredDocumentPasswordProtector(IDataProtectionProvider dataProtectionProvider)
        {
            _protector = dataProtectionProvider.CreateProtector(
                "KMLabs.ZakaInsights.StoredDocumentPassword.v1");
        }

        /// <inheritdoc />
        public string Protect(string password) => _protector.Protect(password);

        /// <inheritdoc />
        public string Unprotect(string protectedPassword) => _protector.Unprotect(protectedPassword);
    }
}
