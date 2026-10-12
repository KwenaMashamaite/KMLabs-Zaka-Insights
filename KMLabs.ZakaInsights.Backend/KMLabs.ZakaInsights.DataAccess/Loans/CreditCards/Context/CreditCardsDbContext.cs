using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Entities;
using KMLabs.ZakaInsights.DataAccess.Security;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Context
{
    /// <summary>
    /// Provides persistence owned by the credit-card loan category.
    /// </summary>
    public sealed class CreditCardsDbContext : DbContext
    {
        private readonly IDataEncryptor _dataEncryptor;

        /// <summary>
        /// Initializes a new instance of the <see cref="CreditCardsDbContext"/> class.
        /// </summary>
        /// <param name="options">The options used to configure the database context.</param>
        /// <param name="dataEncryptor">The service that protects sensitive stored values.</param>
        public CreditCardsDbContext(DbContextOptions<CreditCardsDbContext> options, IDataEncryptor dataEncryptor)
            : base(options)
        {
            _dataEncryptor = dataEncryptor;
        }

        /// <summary>Gets the computed credit-card account positions.</summary>
        public DbSet<CreditCardAccount> Accounts => Set<CreditCardAccount>();

        /// <inheritdoc />
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("loans_credit_cards");
            modelBuilder.ApplyConfiguration(new Configurations.CreditCardAccountConfiguration());
            EncryptedModelBuilderExtensions.ApplyDataEncryption(modelBuilder, _dataEncryptor);
            base.OnModelCreating(modelBuilder);
        }
    }
}
