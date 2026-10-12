using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Services;
using NSubstitute;

namespace KMLabs.ZakaInsights.Application.Tests.Providers.Benefits;

public sealed class BenefitImportServiceTests
{
    [Test]
    public async Task ImportAsync_MatchingImporter_ForwardsCompleteRequestAndReturnsStatementId()
    {
        var importer = Substitute.For<IBenefitImporter>();
        importer.BenefitType.Returns(BenefitType.PetrolCard);
        importer.Provider.Returns(BenefitProvider.StandardBank);
        importer.ImportType.Returns(StandardBankPetrolCardImportType.Pdf);
        importer
            .ImportAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(73);
        var service = new BenefitImportService([importer]);
        await using var stream = new MemoryStream([1, 2, 3]);
        using var cancellation = new CancellationTokenSource();

        var statementId = await service.ImportAsync(
            BenefitType.PetrolCard,
            BenefitProvider.StandardBank,
            StandardBankPetrolCardImportType.Pdf,
            stream,
            "user-1",
            cancellation.Token);

        Assert.That(statementId, Is.EqualTo(73));
        await importer.Received(1).ImportAsync(stream, "user-1", cancellation.Token);
    }

    [Test]
    public void ImportAsync_UnsupportedSelection_ThrowsWithoutCallingRegisteredImporter()
    {
        var importer = Substitute.For<IBenefitImporter>();
        importer.BenefitType.Returns(BenefitType.PetrolCard);
        importer.Provider.Returns(BenefitProvider.StandardBank);
        importer.ImportType.Returns(StandardBankPetrolCardImportType.Pdf);
        var service = new BenefitImportService([importer]);

        var exception = Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ImportAsync(
                BenefitType.PetrolCard,
                BenefitProvider.StandardBank,
                DayOfWeek.Monday,
                new MemoryStream(),
                "user-1"));

        Assert.That(
            exception!.Message,
            Is.EqualTo(
                "No benefit importer is registered for benefit 'PetrolCard', provider 'StandardBank' and import type 'Monday'."));
        importer.DidNotReceiveWithAnyArgs().ImportAsync(default!, default!, default);
    }
}
