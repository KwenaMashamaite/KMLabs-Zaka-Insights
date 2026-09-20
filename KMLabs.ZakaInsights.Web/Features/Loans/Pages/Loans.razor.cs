namespace KMLabs.ZakaInsights.Web.Features.Loans.Pages
{
    /// <summary>
    /// Displays loan information derived from imported statements.
    /// </summary>
    public partial class Loans
    {
        private enum LoanView
        {
            Overview,
            CreditCards,
            CarFinance
        }

        private LoanView activeView;

        private void SetView(LoanView view)
        {
            activeView = view;
        }

    }
}
