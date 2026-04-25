using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Resolver
{
    public class DiscoveryTransactionTypeResolver : IDiscoveryTransactionTypeResolver
    {
        private readonly DiscoveryBankDbContext _db;

        public DiscoveryTransactionTypeResolver(DiscoveryBankDbContext db)
        {
            _db = db;
        }

        public async Task<int> ResolveAsync(string type, CancellationToken ct = default)
        {
            var name = type.Trim();
            if (string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Transaction type is required.");

            var existing = await _db.TransactionTypes.FirstOrDefaultAsync(x => x.Name == name, ct);
            if (existing != null) return existing.Id;

            var transactionType = new DiscoveryTransactionType { Name = name };
            _db.TransactionTypes.Add(transactionType);
            await _db.SaveChangesAsync(ct);

            return transactionType.Id;
        }
    }
}
