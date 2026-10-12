using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using KMLabs.ZakaInsights.DataAccess.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace KMLabs.ZakaInsights.DataAccess.Tests.Benefits.PetrolCard.StandardBank;

public sealed class StandardBankPetrolCardModelTests
{
    private const string Schema = "benefits";

    [Test]
    public void StandardBankPetrolCardModel_PetrolCard_UsesProviderSchemaAndSingleUserConfiguration()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var entityType = model.FindEntityType(typeof(StandardBankPetrolCard))!;
        var userIndex = entityType.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name).SequenceEqual(["UserId"]));

        Assert.Multiple(() =>
        {
            Assert.That(entityType.GetTableName(), Is.EqualTo("PetrolCards"));
            Assert.That(entityType.GetSchema(), Is.EqualTo(Schema));
            Assert.That(entityType.FindProperty(nameof(StandardBankPetrolCard.UserId))!.GetMaxLength(), Is.EqualTo(64));
            Assert.That(entityType.FindProperty(nameof(StandardBankPetrolCard.CompanyLimit))!.GetValueConverter(), Is.Not.Null);
            Assert.That(userIndex.IsUnique, Is.True);
        });
    }

    [Test]
    public void StandardBankPetrolCardModel_Statement_SeparatesProviderOwnedData()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var statementType = model.FindEntityType(typeof(StandardBankPetrolCardStatement))!;
        var vehicleType = model.FindEntityType(typeof(StandardBankPetrolCardVehicle))!;
        var usageType = model.FindEntityType(typeof(StandardBankPetrolCardUsage))!;
        var transactionType = model.FindEntityType(typeof(StandardBankPetrolCardTransaction))!;

        Assert.Multiple(() =>
        {
            Assert.That(statementType.GetTableName(), Is.EqualTo("Statements"));
            Assert.That(vehicleType.GetTableName(), Is.EqualTo("Vehicles"));
            Assert.That(usageType.GetTableName(), Is.EqualTo("Usages"));
            Assert.That(transactionType.GetTableName(), Is.EqualTo("Transactions"));
            Assert.That(new[] { statementType, vehicleType, usageType, transactionType }
                .Select(entityType => entityType.GetSchema()), Is.All.EqualTo(Schema));
            Assert.That(statementType.FindProperty(nameof(StandardBankPetrolCardStatement.CompanyName))!.GetMaxLength(),
                Is.EqualTo(200));
        });
    }

    [Test]
    public void StandardBankPetrolCardModel_Statement_UsesOneToOneSnapshotsAndCascadeDelete()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var statementType = model.FindEntityType(typeof(StandardBankPetrolCardStatement))!;
        var vehicleForeignKey = model.FindEntityType(typeof(StandardBankPetrolCardVehicle))!
            .GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(StandardBankPetrolCardStatement));
        var usageForeignKey = model.FindEntityType(typeof(StandardBankPetrolCardUsage))!
            .GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(StandardBankPetrolCardStatement));
        var transactionForeignKey = model.FindEntityType(typeof(StandardBankPetrolCardTransaction))!
            .GetForeignKeys()
            .Single(foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(StandardBankPetrolCardStatement));
        var statementMonthIndex = statementType.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["PetrolCardId", "StatementMonth"]));

        Assert.Multiple(() =>
        {
            Assert.That(vehicleForeignKey.IsUnique, Is.True);
            Assert.That(usageForeignKey.IsUnique, Is.True);
            Assert.That(vehicleForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade));
            Assert.That(usageForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade));
            Assert.That(transactionForeignKey.DeleteBehavior, Is.EqualTo(DeleteBehavior.Cascade));
            Assert.That(statementMonthIndex.IsUnique, Is.True);
        });
    }

    [Test]
    public void StandardBankPetrolCardModel_Usage_ContainsOnlyFuelConsumptionMetrics()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var usageType = model.FindEntityType(typeof(StandardBankPetrolCardUsage))!;
        var persistedUsageProperties = usageType.GetProperties()
            .Select(property => property.Name)
            .ToArray();

        Assert.That(persistedUsageProperties, Is.EquivalentTo(new[]
        {
            nameof(StandardBankPetrolCardUsage.Id),
            nameof(StandardBankPetrolCardUsage.StatementId),
            nameof(StandardBankPetrolCardUsage.KilometresCovered),
            nameof(StandardBankPetrolCardUsage.LitresFuelled),
            nameof(StandardBankPetrolCardUsage.AverageLitresPer100Kilometres),
            nameof(StandardBankPetrolCardUsage.AverageKilometresPerLitre)
        }));
    }

    [Test]
    public void StandardBankPetrolCardModel_StatementAndTransactions_PersistProviderReportedTotals()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var statementType = model.FindEntityType(typeof(StandardBankPetrolCardStatement))!;
        var transactionType = model.FindEntityType(typeof(StandardBankPetrolCardTransaction))!;

        Assert.Multiple(() =>
        {
            Assert.That(statementType.FindProperty(nameof(StandardBankPetrolCardStatement.TotalAmount))!.GetValueConverter(),
                Is.Not.Null);
            Assert.That(transactionType.FindProperty(nameof(StandardBankPetrolCardTransaction.TotalAmount))!.GetValueConverter(),
                Is.Not.Null);
            Assert.That(transactionType.FindProperty(nameof(StandardBankPetrolCardTransaction.TransactionTime))!.IsNullable,
                Is.True);
            Assert.That(transactionType.FindProperty("CategoryCode"), Is.Null);
            Assert.That(transactionType.FindProperty("PrivateIndicator"), Is.Null);
            Assert.That(transactionType.FindProperty("ProviderCode"), Is.Null);
            Assert.That(transactionType.FindProperty("WarningCodes"), Is.Null);
        });
    }

    private static StandardBankPetrolCardDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<StandardBankPetrolCardDbContext>()
            .UseNpgsql("Host=localhost;Database=model-test")
            .Options;
        return new StandardBankPetrolCardDbContext(options, new PlaintextDataEncryptor());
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

        public IReadOnlyCollection<string> CreateLookupCandidates(string normalizedValue, string purpose)
        {
            return [normalizedValue];
        }
    }
}
