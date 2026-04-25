using MudBlazor;

namespace KMLabs.ZakaInsights.Web.Components.Layout
{
    public partial class MainLayout
    {
        private readonly MudTheme theme = new()
        {
            PaletteLight = new PaletteLight
            {
                Primary = "#050505",
                PrimaryDarken = "#000000",
                PrimaryLighten = "#2a2a2a",
                Secondary = "#050505",
                Background = "#ffffff",
                Surface = "#ffffff",
                TextPrimary = "#050505",
                TextSecondary = "#505050"
            },
            LayoutProperties = new LayoutProperties
            {
                DefaultBorderRadius = "8px"
            }
        };
    }
}
