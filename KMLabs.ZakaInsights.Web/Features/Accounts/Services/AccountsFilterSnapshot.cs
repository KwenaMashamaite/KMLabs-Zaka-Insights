using KMLabs.ZakaInsights.DTOs.Financial;

namespace KMLabs.ZakaInsights.Web.Features.Accounts.Services
{
    public sealed record AccountsFilterSnapshot(
        string Provider,
        ZInAccountKind? AccountType,
        bool FiltersExpanded);
}
