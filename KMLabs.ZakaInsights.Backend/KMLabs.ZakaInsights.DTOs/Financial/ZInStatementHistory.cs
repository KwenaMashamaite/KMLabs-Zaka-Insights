namespace KMLabs.ZakaInsights.DTOs.Financial
{
    public sealed record ZInStatementHistory(
        DateTime Month,
        DateTime UploadedAtUtc,
        int? DocumentId = null);
}
