using KMLabs.ZakaInsights.DTOs.Settings;
using KMLabs.ZakaInsights.Web.Clients;
using KMLabs.ZakaInsights.Web.Features.Settings.Services;
using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Features.Settings.Pages
{
    public partial class Settings : IDisposable
    {
        [Inject]
        private IThemePreferenceService ThemePreferenceService { get; set; } = default!;

        [Inject]
        private IZakaInsightsClient ZakaInsightsClient { get; set; } = default!;

        private bool isDarkMode;
        private bool internalTransferMatchingEnabled = true;
        private bool crossBankTransferMatchingEnabled = true;
        private string? errorMessage;
        private bool isLoadingFinancialSettings;
        private bool isDocumentPasswordSet;
        private bool isDocumentPasswordDialogOpen;

        protected override void OnInitialized()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            ThemePreferenceService.ThemeChanged += OnThemeChanged;
        }

        protected override async Task OnInitializedAsync()
        {
            await LoadFinancialSettingsAsync();
            await LoadDocumentPasswordStatusAsync();
        }

        private async Task LoadDocumentPasswordStatusAsync()
        {
            try
            {
                var status = await ZakaInsightsClient.GetAsync<DocumentPasswordStatus>("api/settings/document-password");
                isDocumentPasswordSet = status.IsSet;
            }
            catch (Exception ex) { errorMessage = ex.Message; }
        }

        private void OpenDocumentPasswordDialog() => isDocumentPasswordDialogOpen = true;
        private void CloseDocumentPasswordDialog() => isDocumentPasswordDialogOpen = false;
        private void DocumentPasswordSaved()
        {
            isDocumentPasswordSet = true;
            isDocumentPasswordDialogOpen = false;
        }

        public void Dispose()
        {
            ThemePreferenceService.ThemeChanged -= OnThemeChanged;
        }

        private async Task SetDarkModeAsync(bool enabled)
        {
            try
            {
                errorMessage = null;
                await ThemePreferenceService.SetDarkModeAsync(enabled);
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
        }

        private async Task LoadFinancialSettingsAsync()
        {
            try
            {
                isLoadingFinancialSettings = true;
                errorMessage = null;
                var settings = await ZakaInsightsClient
                    .GetAsync<FinancialSettings>("api/settings/financial");
                internalTransferMatchingEnabled = settings.InternalTransferMatchingEnabled;
                crossBankTransferMatchingEnabled = settings.CrossBankTransferMatchingEnabled;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                isLoadingFinancialSettings = false;
            }
        }

        private async Task SetInternalTransferMatchingAsync(bool enabled)
        {
            try
            {
                errorMessage = null;
                var settings = await ZakaInsightsClient.PutAsync<FinancialSettings, FinancialSettings>(
                    "api/settings/financial",
                    new FinancialSettings(enabled, crossBankTransferMatchingEnabled));
                internalTransferMatchingEnabled = settings.InternalTransferMatchingEnabled;
                crossBankTransferMatchingEnabled = settings.CrossBankTransferMatchingEnabled;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
        }

        private async Task SetCrossBankTransferMatchingAsync(bool enabled)
        {
            try
            {
                errorMessage = null;
                var settings = await ZakaInsightsClient.PutAsync<FinancialSettings, FinancialSettings>(
                    "api/settings/financial",
                    new FinancialSettings(internalTransferMatchingEnabled, enabled));
                internalTransferMatchingEnabled = settings.InternalTransferMatchingEnabled;
                crossBankTransferMatchingEnabled = settings.CrossBankTransferMatchingEnabled;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
            }
        }

        private void OnThemeChanged()
        {
            isDarkMode = ThemePreferenceService.IsDarkMode;
            _ = InvokeAsync(StateHasChanged);
        }
    }
}
