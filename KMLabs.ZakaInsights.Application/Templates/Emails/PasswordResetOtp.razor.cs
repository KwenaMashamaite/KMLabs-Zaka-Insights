using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Application.Templates.Emails
{
    public partial class PasswordResetOtp
    {
        [Parameter]
        public string Name { get; set; } = string.Empty;

        [Parameter]
        public string Code { get; set; } = string.Empty;

        [Parameter]
        public int ExpiresInMinutes { get; set; }
    }
}
