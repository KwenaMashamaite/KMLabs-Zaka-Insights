using System.Security.Claims;
using KMLabs.ZakaInsights.Web.Features.Settings.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using MudBlazor;

namespace KMLabs.ZakaInsights.Web.Components.Layout
{
    public partial class MainLayout : IDisposable
    {
        [Inject]
        private NavigationManager Navigation { get; set; } = default!;

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = default!;

        [Inject]
        private IThemePreferenceService ThemePreferenceService { get; set; } = default!;

        private bool isProfileMenuOpen;
        private bool isMoreMenuOpen;
        private bool isDarkMode;
        private ErrorBoundary? errorBoundary;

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
            PaletteDark = new PaletteDark
            {
                Primary = "#ffffff",
                PrimaryDarken = "#d7d7d7",
                PrimaryLighten = "#ffffff",
                Secondary = "#ffffff",
                Background = "#0f0f0f",
                Surface = "#171717",
                TextPrimary = "#f7f7f7",
                TextSecondary = "#b8b8b8",
                DrawerBackground = "#111111",
                AppbarBackground = "#111111"
            },
            LayoutProperties = new LayoutProperties
            {
                DefaultBorderRadius = "8px"
            }
        };

        protected override void OnInitialized()
        {
            Navigation.LocationChanged += OnLocationChanged;
            ThemePreferenceService.ThemeChanged += OnThemeChanged;
        }

        public void Dispose()
        {
            Navigation.LocationChanged -= OnLocationChanged;
            ThemePreferenceService.ThemeChanged -= OnThemeChanged;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                await ThemePreferenceService.InitializeAsync();
            }
        }

        private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
        {
            isProfileMenuOpen = false;
            isMoreMenuOpen = false;
            errorBoundary?.Recover();
            _ = InvokeAsync(async () =>
            {
                try
                {
                    await JsRuntime.InvokeVoidAsync(
                        "document.body.classList.remove",
                        "modal-scroll-lock");
                }
                catch
                {
                    // Navigation cleanup should never take down the circuit.
                }

                StateHasChanged();
            });
        }

        private void ToggleProfileMenu()
        {
            isMoreMenuOpen = false;
            isProfileMenuOpen = !isProfileMenuOpen;
        }

        private void CloseProfileMenu()
        {
            isProfileMenuOpen = false;
        }

        private void ToggleMoreMenu()
        {
            isProfileMenuOpen = false;
            isMoreMenuOpen = !isMoreMenuOpen;
        }

        private void CloseMoreMenu()
        {
            isMoreMenuOpen = false;
        }

        private string GetMoreTriggerClass() =>
            IsPathActive("/documents") ||
            IsPathActive("/accounts") ||
            IsPathActive("/uploads", true) ||
            IsPathActive("/about")
                ? "top-tabs-more-trigger active"
                : "top-tabs-more-trigger";

        private string GetMoreLinkClass(string path, bool matchPrefix = false) =>
            IsPathActive(path, matchPrefix) ? "top-tabs-more-link active" : "top-tabs-more-link";

        private bool IsPathActive(string path, bool matchPrefix = false)
        {
            var currentPath = new Uri(Navigation.Uri).AbsolutePath.TrimEnd('/');
            var targetPath = path.TrimEnd('/');

            return matchPrefix
                ? currentPath.Equals(targetPath, StringComparison.OrdinalIgnoreCase) ||
                    currentPath.StartsWith($"{targetPath}/", StringComparison.OrdinalIgnoreCase)
                : currentPath.Equals(targetPath, StringComparison.OrdinalIgnoreCase);
        }

        private void OnThemeChanged()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            _ = InvokeAsync(StateHasChanged);
        }

        private void RecoverFromError()
        {
            errorBoundary?.Recover();
        }

        private static string GetErrorMessage(Exception exception)
        {
            return string.IsNullOrWhiteSpace(exception.Message)
                ? "The page could not complete the last action. Try again in a moment."
                : exception.Message;
        }

        private static string GetDisplayName(ClaimsPrincipal user)
        {
            var name = user.FindFirstValue(ClaimTypes.GivenName);
            var surname = user.FindFirstValue(ClaimTypes.Surname);
            var fullName = $"{name} {surname}".Trim();

            if (!string.IsNullOrWhiteSpace(fullName))
            {
                return fullName;
            }

            return user.FindFirstValue(ClaimTypes.Email) ?? "Account";
        }

        private static string GetInitials(ClaimsPrincipal user)
        {
            var name = user.FindFirstValue(ClaimTypes.GivenName);
            var surname = user.FindFirstValue(ClaimTypes.Surname);

            var initials = string.Concat(
                GetFirstCharacter(name),
                GetFirstCharacter(surname));

            if (!string.IsNullOrWhiteSpace(initials))
            {
                return initials.ToUpperInvariant();
            }

            return GetFirstCharacter(user.FindFirstValue(ClaimTypes.Email))?.ToUpperInvariant() ?? "A";
        }

        private static string? GetFirstCharacter(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim()[0].ToString();
        }
    }
}
