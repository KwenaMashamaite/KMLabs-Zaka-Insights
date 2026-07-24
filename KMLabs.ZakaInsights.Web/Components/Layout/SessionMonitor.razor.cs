using System.Security.Claims;
using KMLabs.ZakaInsights.Web.Features.Auth.Models;
using KMLabs.ZakaInsights.Web.Auth;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;

namespace KMLabs.ZakaInsights.Web.Components.Layout
{
    /// <summary>
    /// Shows blocking access-token and inactivity countdowns for an authenticated browser session.
    /// </summary>
    public partial class SessionMonitor : IAsyncDisposable
    {
        private const string DialogElementId = "session-timeout-dialog";
        private const string SignOutFormId = "session-signout-form";

        [Inject]
        private IJSRuntime JsRuntime { get; set; } = default!;

        [Inject]
        private NavigationManager Navigation { get; set; } = default!;

        [Inject]
        private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = default!;

        [Inject]
        private IOptions<SessionMonitoringOptions> SessionOptions { get; set; } = default!;

        private readonly CancellationTokenSource monitorCancellation = new();
        private Task? monitorTask;
        private DateTimeOffset? accessTokenExpiresAt;
        private DateTimeOffset? inactivitySignOutAt;
        private SessionDialogReason dialogReason;
        private int remainingSeconds;
        private bool isRefreshingSession;
        private string? refreshErrorMessage;
        private bool isJavaScriptMonitorStarted;
        private int signingOut;

        private string DialogTitle => dialogReason == SessionDialogReason.TokenExpiry
            ? "Your session is about to expire"
            : "Are you still there?";

        private string DialogDescription => dialogReason == SessionDialogReason.TokenExpiry
            ? "Continue to refresh your access. You will be signed out when the countdown reaches zero."
            : "You have been inactive. Stay signed in to reset the inactivity timer.";

        private string CountdownLabel => TimeSpan.FromSeconds(Math.Max(0, remainingSeconds)).ToString(@"mm\:ss");

        private string SignOutAction => dialogReason == SessionDialogReason.Inactivity
            ? "/auth/logout?reason=inactivity"
            : "/auth/logout?reason=token-expired";

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender)
            {
                return;
            }

            await JsRuntime.InvokeVoidAsync("zakaSessionMonitor.start");
            isJavaScriptMonitorStarted = true;
            var expiryMilliseconds = await JsRuntime.InvokeAsync<long?>("zakaSessionMonitor.getSessionExpiresAt");
            if (expiryMilliseconds.HasValue)
            {
                accessTokenExpiresAt = DateTimeOffset.FromUnixTimeMilliseconds(expiryMilliseconds.Value);
            }

            monitorTask = MonitorAsync(monitorCancellation.Token);
        }

        private async Task MonitorAsync(CancellationToken ct)
        {
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

            try
            {
                while (await timer.WaitForNextTickAsync(ct))
                {
                    var now = DateTimeOffset.UtcNow;
                    var tokenRemaining = accessTokenExpiresAt - now;

                    if (tokenRemaining is { } remainingToken && remainingToken <= TimeSpan.Zero)
                    {
                        await SignOutAsync();
                        return;
                    }

                    var warningSeconds = Math.Max(1, SessionOptions.Value.TokenExpiryWarningSeconds);
                    if (tokenRemaining is { } tokenWindow &&
                        tokenWindow <= TimeSpan.FromSeconds(warningSeconds) &&
                        dialogReason != SessionDialogReason.TokenExpiry)
                    {
                        var warningWindowActivity = await GetLastActivityAsync(ct);
                        var warningStartedAt = accessTokenExpiresAt!.Value
                            .Subtract(TimeSpan.FromSeconds(warningSeconds));

                        if (warningWindowActivity >= warningStartedAt &&
                            await TryRefreshSessionAsync(isSilent: true))
                        {
                            continue;
                        }

                        await ShowDialogAsync(SessionDialogReason.TokenExpiry, now + tokenWindow);
                    }

                    if (dialogReason == SessionDialogReason.TokenExpiry && tokenRemaining.HasValue)
                    {
                        await UpdateCountdownAsync(tokenRemaining.Value);
                        continue;
                    }

                    if (dialogReason == SessionDialogReason.Inactivity)
                    {
                        var inactivityRemaining = (inactivitySignOutAt ?? now) - now;
                        if (inactivityRemaining <= TimeSpan.Zero)
                        {
                            await SignOutAsync();
                            return;
                        }

                        await UpdateCountdownAsync(inactivityRemaining);
                        continue;
                    }

                    var lastActivity = await GetLastActivityAsync(ct);
                    var inactivityTimeout = TimeSpan.FromMinutes(
                        Math.Max(1, SessionOptions.Value.InactivityTimeoutMinutes));

                    if (now - lastActivity >= inactivityTimeout)
                    {
                        var countdown = TimeSpan.FromSeconds(
                            Math.Max(1, SessionOptions.Value.InactivitySignOutCountdownSeconds));
                        inactivitySignOutAt = now + countdown;
                        await ShowDialogAsync(SessionDialogReason.Inactivity, inactivitySignOutAt.Value);
                    }
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // Normal component disposal.
            }
            catch (JSDisconnectedException)
            {
                // The browser circuit has already ended.
            }
        }

        private async Task ShowDialogAsync(SessionDialogReason reason, DateTimeOffset deadline)
        {
            await InvokeAsync(() =>
            {
                dialogReason = reason;
                remainingSeconds = GetRemainingSeconds(deadline - DateTimeOffset.UtcNow);
                StateHasChanged();
            });
            await JsRuntime.InvokeVoidAsync("zakaSessionMonitor.activateDialog", DialogElementId);
        }

        private async Task UpdateCountdownAsync(TimeSpan remaining)
        {
            var nextValue = GetRemainingSeconds(remaining);
            if (nextValue == remainingSeconds)
            {
                return;
            }

            await InvokeAsync(() =>
            {
                remainingSeconds = nextValue;
                StateHasChanged();
            });
        }

        private async Task ContinueSessionAsync()
        {
            await TryRefreshSessionAsync(isSilent: false);
        }

        private async Task<bool> TryRefreshSessionAsync(bool isSilent)
        {
            if (isRefreshingSession)
            {
                return false;
            }

            isRefreshingSession = true;
            refreshErrorMessage = null;

            try
            {
                var refresh = await JsRuntime.InvokeAsync<AuthTokenResponse?>(
                    "zakaSessionMonitor.refreshSession");
                if (refresh == null)
                {
                    if (!isSilent)
                    {
                        refreshErrorMessage = "Your session could not be refreshed. Try again before the countdown ends.";
                    }

                    return false;
                }

                var refreshedExpiry = new DateTimeOffset(refresh.ExpiresAt.ToUniversalTime());
                accessTokenExpiresAt = refreshedExpiry;
                UpdateAuthenticationState(refresh, refreshedExpiry);
                if (!isSilent)
                {
                    await JsRuntime.InvokeVoidAsync("zakaSessionMonitor.resetActivity");
                    await CloseDialogAsync();
                }

                return true;
            }
            catch (JSException)
            {
                if (!isSilent)
                {
                    refreshErrorMessage = "Your session could not be refreshed. Check your connection and try again.";
                }

                return false;
            }
            finally
            {
                isRefreshingSession = false;
                await InvokeAsync(StateHasChanged);
            }
        }

        private async Task<DateTimeOffset> GetLastActivityAsync(CancellationToken ct)
        {
            var lastActivityMilliseconds = await JsRuntime.InvokeAsync<long>(
                "zakaSessionMonitor.getLastActivityAt",
                ct);
            return DateTimeOffset.FromUnixTimeMilliseconds(lastActivityMilliseconds);
        }

        private void UpdateAuthenticationState(AuthTokenResponse refresh, DateTimeOffset refreshedExpiry)
        {
            if (AuthenticationStateProvider is not IHostEnvironmentAuthenticationStateProvider hostProvider)
            {
                return;
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, refresh.Profile.Id),
                new(ClaimTypes.GivenName, refresh.Profile.Name),
                new(ClaimTypes.Surname, refresh.Profile.Surname),
                new(ClaimTypes.Email, refresh.Profile.Email),
                new("access_token", refresh.AccessToken),
                new("access_token_expires_at", refreshedExpiry.ToString("O"))
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            hostProvider.SetAuthenticationState(Task.FromResult(new AuthenticationState(principal)));
        }

        private async Task CancelInactivityWarning()
        {
            await JsRuntime.InvokeVoidAsync("zakaSessionMonitor.resetActivity");
            inactivitySignOutAt = null;
            await CloseDialogAsync();
        }

        private async Task CloseDialogAsync()
        {
            dialogReason = SessionDialogReason.None;
            remainingSeconds = 0;
            refreshErrorMessage = null;
            await JsRuntime.InvokeVoidAsync("zakaSessionMonitor.deactivateDialog");
            await InvokeAsync(StateHasChanged);
        }

        private async Task SignOutAsync()
        {
            if (Interlocked.Exchange(ref signingOut, 1) != 0)
            {
                return;
            }

            try
            {
                await JsRuntime.InvokeVoidAsync("zakaSessionMonitor.submitForm", SignOutFormId);
            }
            catch (JSDisconnectedException)
            {
                var reason = dialogReason == SessionDialogReason.Inactivity
                    ? "inactivity"
                    : "token-expired";
                Navigation.NavigateTo($"/auth/session-expired?reason={reason}", forceLoad: true);
            }
        }

        private static int GetRemainingSeconds(TimeSpan remaining)
        {
            return Math.Max(0, (int)Math.Ceiling(remaining.TotalSeconds));
        }

        /// <inheritdoc />
        public async ValueTask DisposeAsync()
        {
            monitorCancellation.Cancel();

            if (monitorTask != null)
            {
                try
                {
                    await monitorTask;
                }
                catch (OperationCanceledException)
                {
                    // Normal component disposal.
                }
            }

            if (isJavaScriptMonitorStarted)
            {
                try
                {
                    await JsRuntime.InvokeVoidAsync("zakaSessionMonitor.stop");
                }
                catch (JSDisconnectedException)
                {
                    // The browser circuit has already ended.
                }
            }

            monitorCancellation.Dispose();
        }

        private enum SessionDialogReason
        {
            None,
            TokenExpiry,
            Inactivity
        }
    }
}
