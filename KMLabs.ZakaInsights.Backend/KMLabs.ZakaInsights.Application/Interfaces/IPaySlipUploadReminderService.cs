namespace KMLabs.ZakaInsights.Application.Interfaces
{
    /// <summary>
    /// Sends due payslip and budget setup reminders for users that enabled them.
    /// </summary>
    public interface IPaySlipUploadReminderService
    {
        /// <summary>
        /// Sends every reminder that is due at the current scheduler run.
        /// </summary>
        /// <param name="ct">A token used to cancel the operation.</param>
        /// <returns>The number of reminders sent.</returns>
        Task<int> SendDueRemindersAsync(CancellationToken ct = default);
    }
}
