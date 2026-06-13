namespace KMLabs.ZakaInsights.Web.Features.Settings.Services
{
    public interface IThemePreferenceService
    {
        event Action? ThemeChanged;

        bool IsDarkMode { get; }

        Task InitializeAsync();

        Task SetDarkModeAsync(bool enabled);
    }
}
