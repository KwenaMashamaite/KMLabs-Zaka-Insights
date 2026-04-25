namespace KMLabs.ZakaInsights.Application.Interfaces
{
    public interface IDiscoveryBankService
    {
        Task ImportStatementAsync(Stream stream, CancellationToken ct = default);
    }
}
 
