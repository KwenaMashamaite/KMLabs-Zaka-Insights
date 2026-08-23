using KMLabs.ZakaInsights.DataAccess.Categorization.Context;
using KMLabs.ZakaInsights.DataAccess.Categorization.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace KMLabs.ZakaInsights.DataAccess.Tests;

public sealed class CustomTransactionCategoryModelTests
{
    [Test]
    public void CategorizationModel_EnforcesSharedCustomCategoryIdentityAndTimestamps()
    {
        var options = new DbContextOptionsBuilder<CategorizationDbContext>()
            .UseNpgsql("Host=localhost;Database=model-test")
            .Options;
        using var context = new CategorizationDbContext(options);

        var model = context.GetService<IDesignTimeModel>().Model;
        var entityType = model.FindEntityType(typeof(CustomTransactionCategory))!;
        var userAndNameIndex = entityType.GetIndexes().Single(index =>
            index.Properties.Select(property => property.Name)
                .SequenceEqual(["UserId", "Name"]));

        Assert.Multiple(() =>
        {
            Assert.That(entityType.GetTableName(), Is.EqualTo("CustomTransactionCategories"));
            Assert.That(entityType.GetSchema(), Is.EqualTo("categorization"));
            Assert.That(entityType.FindProperty("Name")!.GetMaxLength(), Is.EqualTo(150));
            Assert.That(entityType.FindProperty("CreatedAtUtc")!.IsNullable, Is.False);
            Assert.That(entityType.FindProperty("UpdatedAtUtc")!.IsNullable, Is.False);
            Assert.That(userAndNameIndex.IsUnique, Is.True);
        });
    }
}
