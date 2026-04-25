namespace KMLabs.ZakaInsights.Application.Interfaces
{
    public interface ICapitecBankService
    {
        Task ImportStatementAsync(Stream stream, CancellationToken ct = default);
    }
}
