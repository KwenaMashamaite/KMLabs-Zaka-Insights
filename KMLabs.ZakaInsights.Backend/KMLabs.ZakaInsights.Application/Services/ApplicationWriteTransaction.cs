using System.Data;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services;

/// <summary>Owns the database boundary for a final validation and write against a scoped application store.</summary>
internal static class ApplicationWriteTransaction
{
    internal static async Task<T> RunAsync<T>(DbContext database, Func<CancellationToken, Task<T>> write,
        Func<T, bool> isApplied, CancellationToken ct)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var outcome = await write(ct);
        if (isApplied(outcome))
        {
            await transaction.CommitAsync(ct);
        }

        return outcome;
    }
}
