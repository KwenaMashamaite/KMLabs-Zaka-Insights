using KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Models;

namespace KMLabs.ZakaInsights.DocumentsImporter.Statements.Core.Processing
{
    public static class StatementRangeDetector
    {
        public static bool HasOverlap(
            DateTime requestedFrom,
            DateTime requestedTo,
            IEnumerable<StatementDateRange> existingRanges)
        {
            var from = requestedFrom.Date;
            var to = requestedTo.Date;

            return existingRanges.Any(range =>
                range.FromDate <= to &&
                range.ToDate >= from);
        }

        public static IReadOnlyList<StatementDateRange> GetSuggestedRanges(
            DateTime requestedFrom,
            DateTime requestedTo,
            IEnumerable<StatementDateRange> existingRanges)
        {
            var from = requestedFrom.Date;
            var to = requestedTo.Date;
            var suggestions = new List<StatementDateRange>();
            var cursor = from;

            foreach (var range in existingRanges
                .Where(r => r.FromDate <= to && r.ToDate >= from)
                .OrderBy(r => r.FromDate))
            {
                var existingFrom = range.FromDate < from ? from : range.FromDate;
                var existingTo = range.ToDate > to ? to : range.ToDate;

                if (cursor < existingFrom)
                {
                    suggestions.Add(new StatementDateRange(cursor, existingFrom.AddDays(-1)));
                }

                if (cursor <= existingTo)
                {
                    cursor = existingTo.AddDays(1);
                }
            }

            if (cursor <= to)
            {
                suggestions.Add(new StatementDateRange(cursor, to));
            }

            return suggestions;
        }
    }
}
