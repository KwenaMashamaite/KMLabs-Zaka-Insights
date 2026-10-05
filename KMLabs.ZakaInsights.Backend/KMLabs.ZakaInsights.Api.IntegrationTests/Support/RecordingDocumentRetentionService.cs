using KMLabs.ZakaInsights.Application.Interfaces;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Support;

internal sealed class RecordingDocumentRetentionService : IDocumentRetentionService
{
    private readonly Dictionary<string, Exception> _failures = new(StringComparer.OrdinalIgnoreCase);

    internal List<RetainedImport> Imports { get; } = [];

    internal void Reset()
    {
        Imports.Clear();
        _failures.Clear();
    }

    internal void Fail(string fileName, Exception exception) => _failures[fileName] = exception;

    public Task ImportCapitecStatementAsync(
        Stream content,
        string fileName,
        string? contentType,
        CancellationToken ct = default) =>
        RecordAsync("capitec-statement", content, fileName, contentType, ct);

    public Task ImportDiscoveryStatementAsync(
        Stream content,
        string fileName,
        string? contentType,
        CancellationToken ct = default) =>
        RecordAsync("discovery-statement", content, fileName, contentType, ct);

    public Task ImportDiscoveryTransactionsAsync(
        Stream content,
        string fileName,
        string? contentType,
        CancellationToken ct = default) =>
        RecordAsync("discovery-transactions", content, fileName, contentType, ct);

    public Task ImportPaySlipAsync(
        Stream content,
        string provider,
        string fileName,
        string? contentType,
        CancellationToken ct = default) =>
        RecordAsync($"payslip:{provider}", content, fileName, contentType, ct);

    public Task ImportBenefitAsync(
        Stream content,
        string benefit,
        string provider,
        string fileName,
        string? contentType,
        CancellationToken ct = default) =>
        RecordAsync($"benefit:{benefit}:{provider}", content, fileName, contentType, ct);

    private async Task RecordAsync(
        string operation,
        Stream content,
        string fileName,
        string? contentType,
        CancellationToken ct)
    {
        if (_failures.TryGetValue(fileName, out var exception))
        {
            throw exception;
        }

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        Imports.Add(new RetainedImport(operation, fileName, contentType, buffer.ToArray()));
    }
}

internal sealed record RetainedImport(
    string Operation,
    string FileName,
    string? ContentType,
    byte[] Content);
