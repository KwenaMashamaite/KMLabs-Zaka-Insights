namespace KMLabs.ZakaInsights.Web.Features.Accounts.Services
{
    public sealed class AccountsFilterState : IAccountsFilterState
    {
        public AccountsFilterSnapshot? Snapshot { get; set; }
    }
}
