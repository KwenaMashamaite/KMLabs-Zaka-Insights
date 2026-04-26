using System.Security.Claims;
using MudBlazor;

namespace KMLabs.ZakaInsights.Web.Components.Layout
{
    public partial class MainLayout
    {
        private bool isProfileMenuOpen;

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

        private void ToggleProfileMenu()
        {
            isProfileMenuOpen = !isProfileMenuOpen;
        }

        private void CloseProfileMenu()
        {
            isProfileMenuOpen = false;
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
