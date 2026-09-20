using KMLabs.ZakaInsights.DataAccess.Interfaces;
using KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Context;
using KMLabs.ZakaInsights.DataAccess.Loans.CreditCards.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace KMLabs.ZakaInsights.DataAccess.Tests;

public sealed class CreditCardsModelTests
{
    [Test]
    public void CreditCardsModel_AccountPosition_UsesCategorySchemaAndUniqueAccountIdentity()
    {
        var options = new DbContextOptionsBuilder<CreditCardsDbContext>()
            .UseNpgsql("Host=localhost;Database=model-test")
            .Options;
        using var context = new CreditCardsDbContext(options, new PlaintextDataEncryptor());

        var model = context.GetService<IDesignTimeModel>().Model;
        var entityType = model.FindEntityType(typeof(CreditCardAccount))!;
        var accountIndex = entityType.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["UserId", "Provider", "AccountNumber"]));

        Assert.Multiple(() =>
        {
            Assert.That(entityType.GetTableName(), Is.EqualTo("Accounts"));
            Assert.That(entityType.GetSchema(), Is.EqualTo("loans_credit_cards"));
            Assert.That(entityType.FindProperty("UserId")!.GetMaxLength(), Is.EqualTo(64));
            Assert.That(entityType.FindProperty("Provider")!.GetMaxLength(), Is.EqualTo(32));
            Assert.That(entityType.FindProperty("AccountNumber")!.GetMaxLength(), Is.EqualTo(64));
            Assert.That(entityType.FindProperty("AccountName")!.GetMaxLength(), Is.EqualTo(120));
            Assert.That(entityType.FindProperty("CreditLimit")!.GetValueConverter(), Is.Not.Null);
            Assert.That(entityType.FindProperty("AmountOwed")!.GetValueConverter(), Is.Not.Null);
            Assert.That(entityType.FindProperty("AvailableCredit")!.GetValueConverter(), Is.Not.Null);
            Assert.That(entityType.FindProperty("UtilizationPercent")!.GetValueConverter(), Is.Not.Null);
            Assert.That(accountIndex.IsUnique, Is.True);
        });
    }

    private sealed class PlaintextDataEncryptor : IDataEncryptor
    {
        public string? Protect(string? plaintext, string purpose)
        {
            return plaintext;
        }

        public string? Unprotect(string? storedValue, string purpose)
        {
            return storedValue;
        }

        public string CreateLookup(string normalizedValue, string purpose)
        {
            return normalizedValue;
        }

        public IReadOnlyCollection<string> CreateLookupCandidates(
            string normalizedValue,
            string purpose)
        {
            return [normalizedValue];
        }
    }
}
