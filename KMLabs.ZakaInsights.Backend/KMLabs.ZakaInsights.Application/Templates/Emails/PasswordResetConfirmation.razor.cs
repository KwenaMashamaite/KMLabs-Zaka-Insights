using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Application.Templates.Emails
{
    public partial class PasswordResetConfirmation
    {
        [Parameter]
        public string Name { get; set; } = string.Empty;
    }
}
