using KMLabs.Notifications.Interfaces;
using KMLabs.Notifications.Models;
using KMLabs.ZakaInsights.Application.Interfaces;
using KMLabs.ZakaInsights.Application.Security;
using KMLabs.ZakaInsights.Application.Templates.Emails;
using KMLabs.ZakaInsights.DataAccess.Auth.Context;
using KMLabs.ZakaInsights.DataAccess.Settings.Context;
using Microsoft.EntityFrameworkCore;

namespace KMLabs.ZakaInsights.Application.Services;

/// <inheritdoc />
public sealed class BudgetFinalizationNotificationService : IBudgetFinalizationNotificationService
{
    private readonly AuthDbContext _authDb;
    private readonly SettingsDbContext _settingsDb;
    private readonly IBudgetService _budgetService;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IEmailSender _emailSender;
    private readonly IRazorComponentRenderer _razorComponentRenderer;

    /// <summary>
    /// Creates a budget finalization notification service.
    /// </summary>
    /// <param name="authDb">The authentication data context.</param>
    /// <param name="settingsDb">The settings data context.</param>
    /// <param name="budgetService">The service that provides finalized budget periods.</param>
    /// <param name="currentUserContext">The current user context.</param>
    /// <param name="emailSender">The email sender.</param>
    /// <param name="razorComponentRenderer">The renderer used to create the email body.</param>
    public BudgetFinalizationNotificationService(
        AuthDbContext authDb,
        SettingsDbContext settingsDb,
        IBudgetService budgetService,
        ICurrentUserContext currentUserContext,
        IEmailSender emailSender,
        IRazorComponentRenderer razorComponentRenderer)
    {
        _authDb = authDb;
        _settingsDb = settingsDb;
        _budgetService = budgetService;
        _currentUserContext = currentUserContext;
        _emailSender = emailSender;
        _razorComponentRenderer = razorComponentRenderer;
    }

    /// <inheritdoc />
    public async Task NotifyAsync(int budgetId, CancellationToken ct = default)
    {
        var userId = _currentUserContext.UserId;
        var user = await _authDb.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == userId, ct)
            ?? throw new InvalidOperationException("The registered user account was not found.");
        var notificationEnabled = await _settingsDb.UserSettings
            .AsNoTracking()
            .Where(settings => settings.UserId == userId)
            .Select(settings => (bool?)settings.BudgetFinalizationUpdatesEnabled)
            .SingleOrDefaultAsync(ct) ?? true;
        if (!notificationEnabled)
        {
            return;
        }

        var budget = (await _budgetService.GetBudgetsAsync(ct))
            .SingleOrDefault(item => item.Id == budgetId && item.IsFinalized)
            ?? throw new InvalidOperationException("The finalized budget was not found.");

        var body = await _razorComponentRenderer.RenderAsync<BudgetFinalized>(
            new Dictionary<string, object?>
            {
                [nameof(BudgetFinalized.Name)] = user.Name,
                [nameof(BudgetFinalized.PeriodStart)] = budget.PeriodStartDate,
                [nameof(BudgetFinalized.PeriodEnd)] = budget.PeriodEndDate
            });
        await _emailSender.SendAsync(
            new EmailMessage(
                user.Email,
                user.Name,
                $"Your {budget.Month:MMMM yyyy} budget is finalized",
                body),
            ct);
    }
}
