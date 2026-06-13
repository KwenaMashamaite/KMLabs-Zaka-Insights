using Microsoft.JSInterop;
using Microsoft.AspNetCore.Components.Authorization;
using System.Security.Claims;

namespace KMLabs.ZakaInsights.Web.Features.Settings.Services
{
    public sealed class ThemePreferenceService : IThemePreferenceService, IDisposable
    {
        private readonly IJSRuntime _jsRuntime;
        private readonly AuthenticationStateProvider _authenticationStateProvider;
        private bool _isInitialized;
        private string? _storageKey;

        public ThemePreferenceService(
            IJSRuntime jsRuntime,
            AuthenticationStateProvider authenticationStateProvider)
        {
            _jsRuntime = jsRuntime;
            _authenticationStateProvider = authenticationStateProvider;
            _authenticationStateProvider.AuthenticationStateChanged += OnAuthenticationStateChanged;
        }

        public event Action? ThemeChanged;

        public bool IsDarkMode { get; private set; }

        public async Task InitializeAsync()
        {
            if (_isInitialized)
            {
                return;
            }

            _storageKey = await GetStorageKeyAsync();
            IsDarkMode = await _jsRuntime.InvokeAsync<bool>("zakaTheme.getDarkMode", _storageKey);
            await ApplyAsync();
            _isInitialized = true;
            ThemeChanged?.Invoke();
        }

        public async Task SetDarkModeAsync(bool enabled)
        {
            _storageKey ??= await GetStorageKeyAsync();
            IsDarkMode = enabled;
            await _jsRuntime.InvokeVoidAsync("zakaTheme.setDarkMode", _storageKey, enabled);
            ThemeChanged?.Invoke();
        }

        private Task ApplyAsync()
        {
            return _jsRuntime.InvokeVoidAsync("zakaTheme.applyDarkMode", IsDarkMode).AsTask();
        }

        private void OnAuthenticationStateChanged(Task<AuthenticationState> authenticationStateTask)
        {
            _ = RefreshAsync(authenticationStateTask);
        }

        private async Task RefreshAsync(Task<AuthenticationState> authenticationStateTask)
        {
            var authenticationState = await authenticationStateTask;
            _storageKey = GetStorageKey(authenticationState.User);
            IsDarkMode = await _jsRuntime.InvokeAsync<bool>("zakaTheme.getDarkMode", _storageKey);
            await ApplyAsync();
            ThemeChanged?.Invoke();
        }

        private async Task<string> GetStorageKeyAsync()
        {
            var authenticationState = await _authenticationStateProvider.GetAuthenticationStateAsync();
            return GetStorageKey(authenticationState.User);
        }

        private static string GetStorageKey(ClaimsPrincipal user)
        {
            var userKey =
                user.FindFirstValue(ClaimTypes.NameIdentifier) ??
                user.FindFirstValue(ClaimTypes.Email) ??
                "anonymous";

            return $"zakainsights.darkMode.{userKey}";
        }

        public void Dispose()
        {
            _authenticationStateProvider.AuthenticationStateChanged -= OnAuthenticationStateChanged;
        }
    }
}
