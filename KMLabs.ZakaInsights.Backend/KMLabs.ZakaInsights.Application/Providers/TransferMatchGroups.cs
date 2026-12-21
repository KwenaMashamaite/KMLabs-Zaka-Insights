using System.Globalization;
using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Application.Providers
{
    internal static class TransferMatchGroups
    {
        public static IReadOnlyDictionary<int, string> Build(
            IReadOnlyList<ZInTransaction> candidates,
            IReadOnlyList<TransferMatchPair> pairs)
        {
            var neighbours = new Dictionary<int, List<int>>();
            foreach (var pair in pairs)
            {
                if (pair.SourceIndex < 0 || pair.SourceIndex >= candidates.Count ||
                    pair.DestinationIndex < 0 || pair.DestinationIndex >= candidates.Count ||
                    pair.SourceIndex == pair.DestinationIndex)
                {
                    continue;
                }

                AddNeighbour(neighbours, pair.SourceIndex, pair.DestinationIndex);
                AddNeighbour(neighbours, pair.DestinationIndex, pair.SourceIndex);
            }

            // An existing rule can link a row also matched by another rule. Keep the
            // original eligibility of every row and give the connected group one ID.
            var groups = new Dictionary<int, string>();
            var visited = new HashSet<int>();
            foreach (var start in neighbours.Keys)
            {
                if (!visited.Add(start))
                {
                    continue;
                }

                var members = new List<int>();
                var pending = new Stack<int>();
                pending.Push(start);
                var id = GetIdentity(candidates[start]);
                while (pending.TryPop(out var member))
                {
                    members.Add(member);
                    var identity = GetIdentity(candidates[member]);
                    if (string.CompareOrdinal(identity, id) < 0)
                    {
                        id = identity;
                    }

                    foreach (var neighbour in neighbours[member])
                    {
                        if (visited.Add(neighbour))
                        {
                            pending.Push(neighbour);
                        }
                    }
                }

                foreach (var member in members)
                {
                    groups.Add(member, id);
                }
            }

            return groups;
        }

        private static void AddNeighbour(Dictionary<int, List<int>> neighbours, int from, int to)
        {
            if (!neighbours.TryGetValue(from, out var adjacent))
            {
                adjacent = [];
                neighbours.Add(from, adjacent);
            }

            adjacent.Add(to);
        }

        private static string GetIdentity(ZInTransaction transaction)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{transaction.Provider.ToLowerInvariant()}:{transaction.Id}");
        }
    }
}
