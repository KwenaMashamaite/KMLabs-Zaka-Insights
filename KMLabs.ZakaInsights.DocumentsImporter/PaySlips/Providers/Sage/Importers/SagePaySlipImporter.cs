using KMLabs.ZakaInsights.DataAccess.Salary.Context;
using KMLabs.ZakaInsights.DataAccess.Salary.Entities;
using KMLabs.ZakaInsights.DataAccess.Salary.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Interfaces;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Parser;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Reader;
using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Providers.Sage.Importers
{
    /// <summary>
    /// Imports Sage payslip documents.
    /// </summary>
    internal sealed class SagePaySlipImporter : IPaySlipImporter
    {
        private readonly SalaryDbContext _db;
        private readonly ISagePaySlipReader _reader;
        private readonly ISagePaySlipParser _parser;

        /// <summary>
        /// Initializes a new instance of the <see cref="SagePaySlipImporter"/> class.
        /// </summary>
        /// <param name="db">The salary database context.</param>
        /// <param name="reader">The Sage payslip reader.</param>
        /// <param name="parser">The Sage payslip parser.</param>
        public SagePaySlipImporter(
            SalaryDbContext db,
            ISagePaySlipReader reader,
            ISagePaySlipParser parser)
        {
            _db = db;
            _reader = reader;
            _parser = parser;
        }

        /// <inheritdoc />
        public PaySlipProvider Provider => PaySlipProvider.Sage;

        /// <inheritdoc />
        public async Task<int> ImportAsync(
            Stream stream,
            string userId,
            CancellationToken ct = default)
        {
            Core.Models.PaySlipImport parsed;

            try
            {
                var rows = _reader.ReadRows(stream);
                parsed = _parser.Parse(rows);
            }
            catch (StatementImportValidationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new StatementImportValidationException($"The uploaded file could not be read as a valid Sage PDF payslip. {ex.Message}");
            }

            var provider = Provider.ToString();

            var existing = await _db.PaySlips
                .Include(paySlip => paySlip.Items)
                .FirstOrDefaultAsync(
                    paySlip =>
                        paySlip.UserId == userId &&
                        paySlip.Provider == provider &&
                        paySlip.SalaryMonth == parsed.SalaryMonth,
                    ct);

            if (existing != null)
            {
                _db.PaySlipItems.RemoveRange(existing.Items);

                existing.SalaryMonth = parsed.SalaryMonth;
                existing.CostToCompany = parsed.CostToCompany;
                existing.GrossPay = parsed.GrossPay;
                existing.TotalDeductions = parsed.TotalDeductions;
                existing.NettPay = parsed.NettPay;
                existing.UploadedAtUtc = DateTime.UtcNow;
                AddItems(existing, parsed);

                await _db.SaveChangesAsync(ct);
                return existing.Id;
            }

            var paySlip = new PaySlip
            {
                UserId = userId,
                Provider = provider,
                SalaryMonth = parsed.SalaryMonth,
                CostToCompany = parsed.CostToCompany,
                GrossPay = parsed.GrossPay,
                TotalDeductions = parsed.TotalDeductions,
                NettPay = parsed.NettPay,
                UploadedAtUtc = DateTime.UtcNow
            };

            AddItems(paySlip, parsed);
            _db.PaySlips.Add(paySlip);
            await _db.SaveChangesAsync(ct);

            return paySlip.Id;
        }

        private static void AddItems(PaySlip paySlip, Core.Models.PaySlipImport parsed)
        {
            AddItems(paySlip, parsed.CostToCompanyItems, PaySlipItemType.CostToCompany);
            AddItems(paySlip, parsed.Earnings, PaySlipItemType.Earnings);
            AddItems(paySlip, parsed.Deductions, PaySlipItemType.Deductions);
        }

        private static void AddItems(
            PaySlip paySlip,
            IEnumerable<Core.Models.PaySlipImportItem> items,
            PaySlipItemType type)
        {
            foreach (var item in items)
            {
                paySlip.Items.Add(new PaySlipItem
                {
                    PaySlipItemTypeId = type,
                    Name = item.Name,
                    Amount = item.Amount
                });
            }
        }

    }
}
