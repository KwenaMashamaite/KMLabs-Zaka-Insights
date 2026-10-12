using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Parser;

namespace KMLabs.ZakaInsights.Application.Tests.Providers.Benefits.PetrolCard.StandardBank;

public sealed class StandardBankPetrolCardPdfParserTests
{
    [Test]
    public void Parse_ValidStatement_CapturesCompleteStatementAndAllTransactionRows()
    {
        var statement = new StandardBankPetrolCardPdfParser().Parse(CreateValidExtract());

        Assert.Multiple(() =>
        {
            Assert.That(statement.StatementMonth, Is.EqualTo(new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(statement.CompanyName, Is.EqualTo("ENTELECT SOFTWARE PTY LTD"));
            Assert.That(statement.TotalAmount, Is.EqualTo(221.03m));
            Assert.That(statement.Vehicle.VehicleDescription, Is.EqualTo("2026 VW POLO 1.0 TSI"));
            Assert.That(statement.Vehicle.RegistrationNumber, Is.EqualTo("NF45SLGP"));
            Assert.That(statement.Vehicle.OpeningOdometer, Is.EqualTo(8));
            Assert.That(statement.Vehicle.ClosingOdometer, Is.EqualTo(1022));
            Assert.That(statement.Vehicle.DistanceTravelledKilometres, Is.EqualTo(1014));
            Assert.That(statement.Vehicle.TankCapacityLitres, Is.EqualTo(40m));
            Assert.That(statement.Vehicle.FuelType, Is.EqualTo("Petrol"));
            Assert.That(statement.Usage.KilometresCovered, Is.EqualTo(1014));
            Assert.That(statement.Usage.LitresFuelled, Is.EqualTo(7.40m));
            Assert.That(statement.Usage.AverageLitresPer100Kilometres, Is.EqualTo(1.55m));
            Assert.That(statement.Usage.AverageKilometresPerLitre, Is.EqualTo(64.59m));
            Assert.That(statement.Transactions, Has.Count.EqualTo(2));
        });

        var fuel = statement.Transactions[0];
        var administrationFee = statement.Transactions[1];

        Assert.Multiple(() =>
        {
            Assert.That(fuel.TransactionDate, Is.EqualTo(new DateTime(2026, 9, 21, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(fuel.TransactionTime, Is.EqualTo(new TimeSpan(16, 54, 0)));
            Assert.That(fuel.Description, Is.EqualTo("FUEL"));
            Assert.That(fuel.Merchant, Is.EqualTo("OXFORD FILL ST"));
            Assert.That(fuel.Town, Is.EqualTo("JOHANNESBU"));
            Assert.That(fuel.OilCompany, Is.EqualTo("ENGEN"));
            Assert.That(fuel.Odometer, Is.EqualTo(486));
            Assert.That(fuel.DistanceKilometres, Is.EqualTo(478));
            Assert.That(fuel.Litres, Is.EqualTo(7.40m));
            Assert.That(fuel.TotalAmount, Is.EqualTo(200m));
            Assert.That(fuel.VatInclusiveAmount, Is.Null);
            Assert.That(fuel.InterestAmount, Is.EqualTo(0.58m));
            Assert.That(fuel.CostPerLitre, Is.EqualTo(27.03m));
            Assert.That(fuel.LitresPer100Kilometres, Is.EqualTo(1.55m));
            Assert.That(fuel.KilometresPerLitre, Is.EqualTo(64.59m));
            Assert.That(administrationFee.TransactionTime, Is.Null);
            Assert.That(administrationFee.Description, Is.EqualTo("Admin Fee"));
            Assert.That(administrationFee.TotalAmount, Is.EqualTo(21.03m));
            Assert.That(administrationFee.VatInclusiveAmount, Is.EqualTo(2.74m));
        });
    }

    [Test]
    public void Parse_PurchasesSummaryDiffersFromTransactionTotal_UsesTransactionTotal()
    {
        var statement = new StandardBankPetrolCardPdfParser().Parse(CreateValidExtract());

        Assert.That(statement.TotalAmount, Is.EqualTo(221.03m));
    }

    [Test]
    public void Parse_TransactionRowsDoNotReconcile_ThrowsValidationException()
    {
        var extract = CreateValidExtract();
        extract.Transactions[1] = CreateAdministrationFee(totalAmount: "20.00");

        var exception = Assert.Throws<BenefitImportValidationException>(
            () => new StandardBankPetrolCardPdfParser().Parse(extract));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The Standard Bank petrol-card transaction rows do not reconcile with the provider statement total."));
    }

    [Test]
    public void Parse_UsageDoesNotReconcile_ThrowsValidationException()
    {
        var extract = CreateValidExtract();
        var index = extract.Lines.FindIndex(line => line.Contains("Ltd Ltrs:", StringComparison.Ordinal));
        extract.Lines[index] = "Close Odo 1022 Name: ENTELECT SOFTWARE PTY LTD Next Service: 0 Ltd Ltrs: 8.00";

        var exception = Assert.Throws<BenefitImportValidationException>(
            () => new StandardBankPetrolCardPdfParser().Parse(extract));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The Standard Bank petrol-card usage values do not reconcile with the provider totals."));
    }

    [Test]
    public void Parse_UnrecognisedDocument_ThrowsOfficialDocumentValidationException()
    {
        var extract = new StandardBankPetrolCardPdfExtract();
        extract.Lines.Add("Unrelated PDF document");

        var exception = Assert.Throws<BenefitImportValidationException>(
            () => new StandardBankPetrolCardPdfParser().Parse(extract));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The uploaded PDF does not match the expected official Standard Bank petrol-card statement format."));
    }

    [Test]
    public void Parse_InvalidOptionalTransactionValue_ThrowsFieldSpecificValidationException()
    {
        var extract = CreateValidExtract();
        extract.Transactions[0] = new StandardBankPetrolCardPdfTransactionRow
        {
            Date = "2026/09/21",
            Time = "16:54",
            Description = "FUEL",
            Odometer = "invalid",
            TotalAmount = "200.00"
        };

        var exception = Assert.Throws<BenefitImportValidationException>(
            () => new StandardBankPetrolCardPdfParser().Parse(extract));

        Assert.That(
            exception!.Message,
            Is.EqualTo("The Standard Bank petrol-card transaction on '2026/09/21' contains an invalid odometer."));
    }

    private static StandardBankPetrolCardPdfExtract CreateValidExtract()
    {
        var extract = new StandardBankPetrolCardPdfExtract();
        extract.Lines.AddRange(new[]
        {
            "Registration No: NF45SLGP Fleet Management",
            "Vehicle Transaction Report: 202609",
            "Vehicle: 2026 VW POLO 1.0 TSI e-Tag No.: Tank Capacity: 40",
            "Type of Fuel: Petrol",
            "Open Odo: 8 Ltd Kms: 1014",
            "Close Odo 1022 Name: ENTELECT SOFTWARE PTY LTD Next Service: 0 Ltd Ltrs: 7.40",
            "Kms: 1014",
            "Day Date Time Cat PVT Description Merchant Town Oil Co. Odo Span Litres Total VAT-Incl Interest Cost/Lt L/100 KM/Ltr Warnings",
            "Please Note: provider note Totals: 1 014.00 7.40 221.03 2.74 0.58 27.03 1.55 64.59",
            "Purchases Summary Fuel Oil Tyres Repairs Maint Accidents Toll Fees Misc Total",
            "200.00 0.00 0.00 0.00 0.00 0.00 0.00 0.00 200.00"
        });
        extract.Transactions.Add(CreateFuelTransaction());
        extract.Transactions.Add(CreateAdministrationFee());
        return extract;
    }

    private static StandardBankPetrolCardPdfTransactionRow CreateFuelTransaction()
    {
        return new StandardBankPetrolCardPdfTransactionRow
        {
            Date = "2026/09/21",
            Time = "16:54",
            Description = "FUEL",
            Merchant = "OXFORD FILL ST",
            Town = "JOHANNESBU",
            OilCompany = "ENGEN",
            Odometer = "486",
            DistanceKilometres = "478",
            Litres = "7.40",
            TotalAmount = "200.00",
            InterestAmount = "0.58",
            CostPerLitre = "27.03",
            LitresPer100Kilometres = "1.55",
            KilometresPerLitre = "64.59"
        };
    }

    private static StandardBankPetrolCardPdfTransactionRow CreateAdministrationFee(string totalAmount = "21.03")
    {
        return new StandardBankPetrolCardPdfTransactionRow
        {
            Date = "2026/09/30",
            Time = "VME-CHG",
            Description = "Admin Fee",
            Odometer = "0",
            DistanceKilometres = "0",
            TotalAmount = totalAmount,
            VatInclusiveAmount = "2.74"
        };
    }
}
