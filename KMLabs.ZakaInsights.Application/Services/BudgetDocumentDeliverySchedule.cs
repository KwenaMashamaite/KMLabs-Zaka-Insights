namespace KMLabs.ZakaInsights.Application.Services
{
    /// <summary>
    /// Calculates recurring automated report delivery occurrences within budget-period boundaries.
    /// </summary>
    internal static class BudgetDocumentDeliverySchedule
    {
        /// <summary>
        /// Finds the first configured occurrence after a period closes and before the following period closes.
        /// </summary>
        /// <param name="periodEnd">The closing date of the report's budget period.</param>
        /// <param name="nextPeriodEnd">The closing date of the following budget period, when available.</param>
        /// <param name="dayOfMonth">The recurring calendar day to evaluate, using the month's final day when the requested day does not exist.</param>
        /// <param name="runAt">The local time to apply to the matching calendar day.</param>
        /// <returns>The valid local occurrence, or <c>null</c> when the day falls outside the allowed window.</returns>
        public static DateTime? FindOccurrence(
            DateTime periodEnd,
            DateTime? nextPeriodEnd,
            int dayOfMonth,
            TimeOnly runAt)
        {
            var firstAllowedDate = periodEnd.Date.AddDays(1);
            var lastAllowedDate = nextPeriodEnd?.Date;
            var month = new DateTime(firstAllowedDate.Year, firstAllowedDate.Month, 1);

            for (var index = 0; index < 2; index++)
            {
                var calendarDay = Math.Min(dayOfMonth, DateTime.DaysInMonth(month.Year, month.Month));
                var date = new DateTime(month.Year, month.Month, calendarDay);
                if (date >= firstAllowedDate && (!lastAllowedDate.HasValue || date < lastAllowedDate.Value))
                    return date.Add(runAt.ToTimeSpan());

                month = month.AddMonths(1);
            }

            return null;
        }
    }
}
