using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using CapitecTransaction = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.Transaction;
using DiscoveryTransaction = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransaction;

namespace KMLabs.ZakaInsights.DataAccess.Tests;

public sealed class TransactionSplitModelTests
{
    [Test]
    public void CapitecModel_EnforcesSplitParentRelationship()
    {
        var options = new DbContextOptionsBuilder<CapitecBankDbContext>()
            .UseNpgsql("Host=localhost;Database=model-test")
            .Options;
        using var context = new CapitecBankDbContext(options, new PassthroughEncryptor());

        var model = context.GetService<IDesignTimeModel>().Model;
        AssertSplitConstraint(model.FindEntityType(typeof(CapitecTransaction))!);
    }

    [Test]
    public void DiscoveryModel_EnforcesSplitParentRelationship()
    {
        var options = new DbContextOptionsBuilder<DiscoveryBankDbContext>()
            .UseNpgsql("Host=localhost;Database=model-test")
            .Options;
        using var context = new DiscoveryBankDbContext(options, new PassthroughEncryptor());

        var model = context.GetService<IDesignTimeModel>().Model;
        AssertSplitConstraint(model.FindEntityType(typeof(DiscoveryTransaction))!);
    }

    private static void AssertSplitConstraint(IReadOnlyEntityType entityType)
    {
        var parentProperty = entityType.FindProperty("ParentTransactionId");
        var parentForeignKey = entityType.GetForeignKeys()
            .Single(foreignKey => foreignKey.Properties.Any(property => property.Name == "ParentTransactionId"));

        Assert.Multiple(() =>
        {
            Assert.That(parentProperty, Is.Not.Null);
            Assert.That(parentProperty!.IsNullable, Is.True);
            Assert.That(parentForeignKey.PrincipalEntityType, Is.SameAs(entityType));
            Assert.That(parentForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade));
            Assert.That(entityType.GetCheckConstraints().Select(constraint => constraint.Name),
                Does.Contain("CK_Transactions_ParentTransactionId_NotSelf"));
            Assert.That(entityType.GetIndexes().Any(index =>
                index.Properties.Count == 1 && index.Properties[0].Name == "ParentTransactionId"), Is.True);
        });
    }

    private sealed class PassthroughEncryptor : IDataEncryptor
    {
        public string? Protect(string? plaintext, string purpose) => plaintext;

        public string? Unprotect(string? storedValue, string purpose) => storedValue;

        public string CreateLookup(string normalizedValue, string purpose) => normalizedValue;

        public IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose) =>
            [normalizedValue];
    }
}
