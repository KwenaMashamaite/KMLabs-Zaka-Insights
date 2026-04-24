using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Context;
using KMLabs.ZakaInsights.DataAccess.Banks.Discovery.Entities;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.StatementsImporter.Banks.Discovery.Resolver
{
    using System.Text.RegularExpressions;

    public class DiscoveryTransactionTypeResolver
    {
        private readonly DiscoveryBankDbContext _db;

        public DiscoveryTransactionTypeResolver(DiscoveryBankDbContext db)
        {
            _db = db;
        }

        public async Task<int> ResolveAsync(string details)
        {
            var match = Regex.Match(details,
                @"^(Declined Dom Card Purch|POS Purchase|Debit Order|Group Payment|RPP PayShap|ATM Cash|Fee|Interest|Reward|Online|Transfer|EFT)",
                RegexOptions.IgnoreCase);

            if (!match.Success)
                throw new InvalidOperationException($"Unknown transaction type: '{details}'");

            var name = match.Value.Trim();

            var existing = await _db.TransactionTypes.FirstOrDefaultAsync(x => x.Name == name);
            if (existing != null) return existing.Id;

            var type = new DiscoveryTransactionType { Name = name };
            _db.TransactionTypes.Add(type);
            await _db.SaveChangesAsync();

            return type.Id;
        }
    }
}
