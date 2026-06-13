using KMLabs.ZakaInsights.Web.Features.Settings.Services;
using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Settings.Pages
{
    public partial class Settings : IDisposable
    {
        [Inject]
        private IThemePreferenceService ThemePreferenceService { get; set; } = default!;

        private bool isDarkMode;

        protected override void OnInitialized()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            ThemePreferenceService.ThemeChanged += OnThemeChanged;
        }

        public void Dispose()
        {
            ThemePreferenceService.ThemeChanged -= OnThemeChanged;
        }

        private async Task SetDarkModeAsync(bool enabled)
        {
            await ThemePreferenceService.SetDarkModeAsync(enabled);
        }

        private void OnThemeChanged()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            _ = InvokeAsync(StateHasChanged);
        }
    }
}
