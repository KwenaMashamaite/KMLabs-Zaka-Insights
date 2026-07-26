using AutoMapper;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.DataAccess.Salary.Context;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Core.Enums;
using KMLabs.ZakaInsights.DocumentsImporter.PaySlips.Interfaces;
using KMLabs.ZakaInsights.DTOs.Salary;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services
{
    /// <inheritdoc />
    public sealed class SalaryService : ISalaryService
    {
        private readonly SalaryDbContext _db;
        private readonly IPaySlipImportService _paySlipImportService;
        private readonly ICurrentUserContext _currentUserContext;
        private readonly IMapper _mapper;
        private readonly IDocumentService _documentService;

        /// <summary>
        /// Initializes a new instance of the <see cref="SalaryService"/> class.
        /// </summary>
        /// <param name="db">The salary database context.</param>
        /// <param name="paySlipImportService">The payslip import service.</param>
        /// <param name="currentUserContext">The current user context.</param>
        /// <param name="mapper">The mapper.</param>
        /// <param name="documentService">The service that reports retained document availability.</param>
        public SalaryService(
            SalaryDbContext db,
            IPaySlipImportService paySlipImportService,
            ICurrentUserContext currentUserContext,
            IMapper mapper,
            IDocumentService documentService)
        {
            _db = db;
            _paySlipImportService = paySlipImportService;
            _currentUserContext = currentUserContext;
            _mapper = mapper;
            _documentService = documentService;
        }

        /// <inheritdoc />
        public async Task<int> ImportPaySlipAsync(
            Stream stream,
            string provider,
            CancellationToken ct = default)
        {
            if (!Enum.TryParse<PaySlipProvider>(provider, true, out var parsedProvider))
            {
                throw new InvalidOperationException("Payslip provider is not supported.");
            }

            return await _paySlipImportService.ImportAsync(
                parsedProvider,
                stream,
                _currentUserContext.UserId,
                ct);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<PaySlip>> GetPaySlipsAsync(string? search, CancellationToken ct = default)
        {
            var userId = _currentUserContext.UserId;
            var query = _db.PaySlips
                .AsNoTracking()
                .Include(paySlip => paySlip.Items)
                .Where(paySlip => paySlip.UserId == userId);

            if (!string.IsNullOrWhiteSpace(search))
            {
                var value = search.Trim().ToLowerInvariant();
                query = query.Where(paySlip =>
                    paySlip.Provider.ToLower().Contains(value) ||
                    paySlip.Items.Any(item =>
                        item.Name.ToLower().Contains(value) ||
                        (item.Description != null && item.Description.ToLower().Contains(value))));
            }

            var paySlips = await query
                .OrderByDescending(paySlip => paySlip.SalaryMonth)
                .ToListAsync(ct);

            var result = _mapper.Map<IReadOnlyList<PaySlip>>(paySlips);
            return await ClearUnavailableDocumentReferencesAsync(result, ct);
        }

        /// <inheritdoc />
        public async Task<PaySlip?> GetPaySlipAsync(
            DateTime salaryMonth,
            CancellationToken ct = default)
        {
            var userId = _currentUserContext.UserId;
            var paySlip = await _db.PaySlips
                .AsNoTracking()
                .Include(item => item.Items)
                .Where(item => item.UserId == userId)
                .Where(item =>
                    item.SalaryMonth.Year == salaryMonth.Year &&
                    item.SalaryMonth.Month == salaryMonth.Month)
                .OrderByDescending(item => item.UploadedAtUtc)
                .FirstOrDefaultAsync(ct);

            return paySlip == null ? null : _mapper.Map<PaySlip>(paySlip);
        }

        /// <inheritdoc />
        public async Task DeletePaySlipAsync(int id, CancellationToken ct = default)
        {
            var userId = _currentUserContext.UserId;
            await _db.PaySlips
                .Where(paySlip => paySlip.Id == id)
                .Where(paySlip => paySlip.UserId == userId)
                .ExecuteDeleteAsync(ct);
        }

        private async Task<IReadOnlyList<PaySlip>> ClearUnavailableDocumentReferencesAsync(
            IReadOnlyList<PaySlip> paySlips,
            CancellationToken ct)
        {
            var documentIds = paySlips
                .Where(paySlip => paySlip.DocumentId.HasValue)
                .Select(paySlip => paySlip.DocumentId!.Value)
                .Distinct()
                .ToList();
            if (documentIds.Count == 0)
                return paySlips;

            var availableDocumentIds = await _documentService.GetAvailableIdsAsync(documentIds, ct);
            return paySlips
                .Select(paySlip =>
                    paySlip.DocumentId is { } documentId &&
                    !availableDocumentIds.Contains(documentId)
                        ? paySlip with { DocumentId = null }
                        : paySlip)
                .ToList();
        }
    }
}
