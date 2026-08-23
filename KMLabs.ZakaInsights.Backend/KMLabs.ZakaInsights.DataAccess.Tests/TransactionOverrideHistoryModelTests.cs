using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using CapitecHistory = KMLabs.ZakaInsights.DataAccess.Banks.Capitec.Entities.TransactionOverrideHistory;
using DiscoveryHistory = KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities.DiscoveryTransactionOverrideHistory;

namespace KMLabs.ZakaInsights.DataAccess.Tests;

public sealed class TransactionOverrideHistoryModelTests
{
    [Test]
    public void CapitecModel_EnforcesImmutableOverrideHistoryRelationship()
    {
        var options = new DbContextOptionsBuilder<CapitecBankDbContext>()
            .UseNpgsql("Host=localhost;Database=model-test")
            .Options;
        using var context = new CapitecBankDbContext(options, new PassthroughEncryptor());

        AssertHistoryModel(context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(CapitecHistory))!);
    }

    [Test]
    public void DiscoveryModel_EnforcesImmutableOverrideHistoryRelationship()
    {
        var options = new DbContextOptionsBuilder<DiscoveryBankDbContext>()
            .UseNpgsql("Host=localhost;Database=model-test")
            .Options;
        using var context = new DiscoveryBankDbContext(options, new PassthroughEncryptor());

        AssertHistoryModel(context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(DiscoveryHistory))!);
    }

    private static void AssertHistoryModel(IReadOnlyEntityType entityType)
    {
        var transactionForeignKey = entityType.GetForeignKeys().Single();
        Assert.Multiple(() =>
        {
            Assert.That(entityType.FindProperty("Field")!.IsNullable, Is.False);
            Assert.That(entityType.FindProperty("Field")!.GetMaxLength(), Is.EqualTo(32));
            Assert.That(entityType.FindProperty("ChangedAtUtc")!.IsNullable, Is.False);
            Assert.That(transactionForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade));
            Assert.That(entityType.GetCheckConstraints().Select(constraint => constraint.Name),
                Does.Contain("CK_TransactionOverrideHistory_Field"));
            Assert.That(entityType.GetIndexes().Any(index =>
                index.Properties.Select(property => property.Name)
                    .SequenceEqual(["TransactionId", "ChangedAtUtc"])), Is.True);
        });
    }

    private sealed class PassthroughEncryptor : IDataEncryptor
    {
        public string? Protect(string? plaintext, string purpose) => plaintext;
        public string? Unprotect(string? storedValue, string purpose) => storedValue;
        public string CreateLookup(string normalizedValue, string purpose) => normalizedValue;
        public IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose) => [normalizedValue];
    }
}
