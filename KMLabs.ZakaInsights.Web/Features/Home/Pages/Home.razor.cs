using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using KMLabs.ZakaInsights.Web.Shared.Charts;

namespace KMLabs.ZakaInsights.Web.Features.Home.Pages
{
    public partial class Home
    {
        [CascadingParameter]
        private Task<AuthenticationState> AuthenticationStateTask { get; set; } = default!;

        [Inject]
        private NavigationManager Navigation { get; set; } = default!;

        private static readonly IReadOnlyList<HomeSpendPoint> SpendPoints =
        [
            new("Jan", 5200m),
            new("Feb", 6100m),
            new("Mar", 5800m),
            new("Apr", 6900m),
            new("May", 8420m)
        ];

        private static readonly IReadOnlyList<HomeCategoryPoint> CategoryPoints =
        [
            new("Food", 3400m),
            new("Travel", 2150m),
            new("Bills", 2900m),
            new("Health", 1220m)
        ];

        private static readonly IReadOnlyList<HomeSplitPoint> SplitPoints =
        [
            new("Bills", 42m),
            new("Food", 28m),
            new("Travel", 18m),
            new("Other", 12m)
        ];

        private readonly ApexCharts.ApexChartOptions<HomeSpendPoint> spendChartOptions = ZakaApexChartOptions.Currency<HomeSpendPoint>();
        private readonly ApexCharts.ApexChartOptions<HomeCategoryPoint> categoryChartOptions = ZakaApexChartOptions.Currency<HomeCategoryPoint>();
        private readonly ApexCharts.ApexChartOptions<HomeSplitPoint> splitChartOptions = ZakaApexChartOptions.CurrencyPie<HomeSplitPoint>(useLegend: false);

        private sealed record HomeSpendPoint(string Month, decimal Amount);

        private sealed record HomeCategoryPoint(string Name, decimal Amount);

        private sealed record HomeSplitPoint(string Name, decimal Amount);

        protected override async Task OnInitializedAsync()
        {
            var authenticationState = await AuthenticationStateTask;

            if (authenticationState.User.Identity?.IsAuthenticated == true)
            {
                Navigation.NavigateTo("/overview", replace: true);
            }
        }
    }
}
