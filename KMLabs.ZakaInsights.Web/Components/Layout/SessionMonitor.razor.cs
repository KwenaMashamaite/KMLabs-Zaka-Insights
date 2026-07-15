using KMLabs.ZakaInsights.Web.Auth;
using Microsoft.AspNetCore.Components;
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
        private IOptions<SessionMonitoringOptions> SessionOptions { get; set; } = default!;

        private readonly CancellationTokenSource monitorCancellation = new();
        private Task? monitorTask;
        private DateTimeOffset? accessTokenExpiresAt;
        private DateTimeOffset? inactivitySignOutAt;
        private SessionDialogReason dialogReason;
        private int remainingSeconds;
        private bool tokenWarningDismissed;
        private bool isJavaScriptMonitorStarted;
        private int signingOut;

        private string ReturnUrl
        {
            get
            {
                var relative = Navigation.ToBaseRelativePath(Navigation.Uri);
                return string.IsNullOrWhiteSpace(relative) ? "/" : $"/{relative}";
            }
        }

        private string DialogTitle => dialogReason == SessionDialogReason.TokenExpiry
            ? "Your session is about to expire"
            : "Are you still there?";

        private string DialogDescription => dialogReason == SessionDialogReason.TokenExpiry
            ? "Continue to refresh your access, or cancel and you will be signed out when the countdown reaches zero."
            : "You have been inactive. Cancel to stay signed in and reset the inactivity timer.";

        private string CountdownLabel => TimeSpan.FromSeconds(Math.Max(0, remainingSeconds)).ToString(@"mm\:ss");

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
                    if (!tokenWarningDismissed &&
                        tokenRemaining is { } tokenWindow &&
                        tokenWindow <= TimeSpan.FromSeconds(warningSeconds) &&
                        dialogReason != SessionDialogReason.TokenExpiry)
                    {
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

                    var lastActivityMilliseconds = await JsRuntime.InvokeAsync<long>(
                        "zakaSessionMonitor.getLastActivityAt",
                        ct);
                    var lastActivity = DateTimeOffset.FromUnixTimeMilliseconds(lastActivityMilliseconds);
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

        private async Task CancelTokenWarning()
        {
            tokenWarningDismissed = true;
            await CloseDialogAsync();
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
                Navigation.NavigateTo("/auth/session-expired", forceLoad: true);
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
