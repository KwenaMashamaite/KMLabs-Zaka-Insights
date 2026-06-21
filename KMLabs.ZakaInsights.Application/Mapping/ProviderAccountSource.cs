using KMLabs.ZakaInsights.DTOs.Banking.Common;

namespace KMLabs.ZakaInsights.Application.Mapping
{
    internal sealed record ProviderAccountSource(string Provider, BankAccountInfo Account);
}
