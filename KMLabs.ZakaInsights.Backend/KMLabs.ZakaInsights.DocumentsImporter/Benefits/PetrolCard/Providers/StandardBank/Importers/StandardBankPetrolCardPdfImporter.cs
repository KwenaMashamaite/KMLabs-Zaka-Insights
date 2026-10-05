using AutoMapper;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Context;
using KMLabs.ZakaInsights.DataAccess.Benefits.PetrolCard.StandardBank.Entities;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Core.Exceptions;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Models;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Reader;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DocumentsImporter.Benefits.PetrolCard.Providers.StandardBank.Importers;

/// <summary>
/// Imports Standard Bank petrol-card PDF statements into the provider-owned data store.
/// </summary>
internal sealed class StandardBankPetrolCardPdfImporter : IBenefitImporter
{
    private readonly StandardBankPetrolCardDbContext _db;
    private readonly IStandardBankPetrolCardPdfReader _reader;
    private readonly IStandardBankPetrolCardPdfParser _parser;
    private readonly IMapper _mapper;

    /// <summary>
    /// Initializes a new instance of the <see cref="StandardBankPetrolCardPdfImporter"/> class.
    /// </summary>
    /// <param name="db">The Standard Bank petrol-card context.</param>
    /// <param name="reader">The Standard Bank PDF reader.</param>
    /// <param name="parser">The Standard Bank PDF parser.</param>
    /// <param name="mapper">The model mapper.</param>
    public StandardBankPetrolCardPdfImporter(
        StandardBankPetrolCardDbContext db,
        IStandardBankPetrolCardPdfReader reader,
        IStandardBankPetrolCardPdfParser parser,
        IMapper mapper)
    {
        _db = db;
        _reader = reader;
        _parser = parser;
        _mapper = mapper;
    }

    /// <inheritdoc />
    public BenefitType BenefitType => BenefitType.PetrolCard;

    /// <inheritdoc />
    public BenefitProvider Provider => BenefitProvider.StandardBank;

    /// <inheritdoc />
    public Enum ImportType => StandardBankPetrolCardImportType.Pdf;

    /// <inheritdoc />
    public async Task<int> ImportAsync(
        Stream stream,
        string userId,
        CancellationToken ct = default)
    {
        StandardBankPetrolCardImport parsed;

        try
        {
            parsed = _parser.Parse(_reader.Read(stream));
        }
        catch (BenefitImportValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new BenefitImportValidationException(
                $"The uploaded file could not be read as a valid Standard Bank petrol-card PDF statement. {ex.Message}");
        }

        var petrolCard = await _db.PetrolCards
            .SingleOrDefaultAsync(card => card.UserId == userId, ct);

        if (petrolCard == null)
        {
            petrolCard = new StandardBankPetrolCard
            {
                UserId = userId,
                CompanyLimit = 0m,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

            _db.PetrolCards.Add(petrolCard);
        }

        var statement = await _db.Statements
            .Include(item => item.Vehicle)
            .Include(item => item.Usage)
            .Include(item => item.Transactions)
            .SingleOrDefaultAsync(
                item =>
                    item.PetrolCardId == petrolCard.Id &&
                    item.StatementMonth == parsed.StatementMonth,
                ct);

        if (statement == null)
        {
            statement = _mapper.Map<StandardBankPetrolCardStatement>(parsed);
            statement.PetrolCard = petrolCard;
            statement.UploadedAtUtc = DateTime.UtcNow;
            _db.Statements.Add(statement);
        }
        else
        {
            _db.Vehicles.Remove(statement.Vehicle);
            _db.Usages.Remove(statement.Usage);
            _db.Transactions.RemoveRange(statement.Transactions);

            statement.Vehicle = null!;
            statement.Usage = null!;
            statement.Transactions = [];

            _mapper.Map(parsed, statement);
            statement.UploadedAtUtc = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync(ct);
        return statement.Id;
    }
}
