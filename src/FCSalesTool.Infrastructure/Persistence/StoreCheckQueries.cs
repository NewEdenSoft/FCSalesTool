using FCSalesTool.Domain.Catalogue;
using Microsoft.EntityFrameworkCore;

namespace FCSalesTool.Infrastructure.Persistence;

public static class StoreCheckQueries
{
    /// <summary>
    /// When each store was last checked. Every <see cref="Store"/> has an entry, which is <c>null</c> for a store
    /// that was never checked.
    /// </summary>
    public static async Task<IReadOnlyDictionary<Store, DateTimeOffset?>> LatestPerStoreAsync(
        this IQueryable<StoreCheck> checks, CancellationToken cancellationToken = default)
    {
        var latest = await checks
            .GroupBy(c => c.Store)
            .Select(g => new { Store = g.Key, CheckedAt = g.Max(c => c.CheckedAt) })
            .ToDictionaryAsync(l => l.Store, l => l.CheckedAt, cancellationToken);

        return Enum.GetValues<Store>().ToDictionary(
            store => store,
            store => latest.TryGetValue(store, out var checkedAt) ? checkedAt : (DateTimeOffset?)null);
    }
}
