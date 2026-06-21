namespace KMLabs.ZakaInsights.Web.Features.Accounts.Services
{
    public interface IAccountsFilterState
    {
        AccountsFilterSnapshot? Snapshot { get; set; }
    }
}
