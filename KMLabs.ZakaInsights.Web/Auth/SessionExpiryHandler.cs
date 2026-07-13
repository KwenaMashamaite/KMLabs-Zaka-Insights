using Microsoft.AspNetCore.Components;

namespace KMLabs.ZakaInsights.Web.Auth
{
    /// <summary>
    /// Coordinates a single full-page redirect when an API request reports an expired session.
    /// </summary>
    internal sealed class SessionExpiryHandler : ISessionExpiryHandler
    {
        private readonly NavigationManager _navigation;
        private int _redirecting;

        /// <summary>
        /// Creates a session-expiry handler for the current interactive navigation scope.
        /// </summary>
        /// <param name="navigation">The navigation service used to preserve the current return URL.</param>
        public SessionExpiryHandler(NavigationManager navigation)
        {
            _navigation = navigation;
        }

        /// <summary>
        /// Redirects the browser through the cookie-clearing endpoint while preserving the current page.
        /// </summary>
        /// <returns>A completed task after navigation has been initiated.</returns>
        public Task HandleAsync()
        {
            if (Interlocked.Exchange(ref _redirecting, 1) != 0)
                return Task.CompletedTask;

            var relativeUrl = _navigation.ToBaseRelativePath(_navigation.Uri);
            var returnUrl = string.IsNullOrWhiteSpace(relativeUrl) ? "/" : $"/{relativeUrl}";
            _navigation.NavigateTo(
                $"/auth/session-expired?returnUrl={Uri.EscapeDataString(returnUrl)}",
                forceLoad: true);
            return Task.CompletedTask;
        }
    }
}
