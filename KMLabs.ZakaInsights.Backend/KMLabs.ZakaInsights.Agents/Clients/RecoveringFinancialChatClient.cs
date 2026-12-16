using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using System.ClientModel;
using System.Text.Json;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <summary>
/// Retries a single safe provider call within a fresh, read-only financial chat turn.
/// </summary>
public sealed class RecoveringFinancialChatClient : DelegatingChatClient
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(250);
    private readonly ChatMessage _activeUserMessage;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger _logger;
    private int _retryUsed;

    /// <summary>Wraps the selected provider for a single interactive user turn.</summary>
    /// <param name="innerClient">The provider client underneath framework tool invocation.</param>
    /// <param name="activeUserMessage">The actual user message originating the request.</param>
    /// <param name="timeProvider">Provides the cancellable backoff timer.</param>
    /// <param name="logger">Records sanitized retry diagnostics.</param>
    public RecoveringFinancialChatClient(
        IChatClient innerClient,
        ChatMessage activeUserMessage,
        TimeProvider timeProvider,
        ILogger logger) : base(innerClient)
    {
        _activeUserMessage = activeUserMessage;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        var request = messages.ToArray();
        try
        {
            return await InnerClient.GetResponseAsync(request, options, cancellationToken);
        }
        catch (Exception ex) when (ex is ClientResultException or HttpRequestException)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var activeIndex = GetSafeCurrentMessageIndex(request, options);
            var (status, code, parameter) = GetFailure(ex);
            if (activeIndex < 0 || Volatile.Read(ref _retryUsed) != 0)
            {
                throw;
            }

            IReadOnlyList<ChatMessage>? retryRequest = IsTransient(status, code) ? request : null;
            if (status == 400)
            {
                retryRequest = FinancialChatHistoryMediaFallback.TryCreate(request, activeIndex, code, parameter);
            }

            if (retryRequest is null || Interlocked.CompareExchange(ref _retryUsed, 1, 0) != 0)
            {
                throw;
            }

            _logger.LogWarning("Retrying a Financial Chat inference request. ProviderStatus={ProviderStatus} HistoricalImageFallback={HistoricalImageFallback}",
                status, status == 400);
            await Task.Delay(RetryDelay, _timeProvider, cancellationToken);
            return await InnerClient.GetResponseAsync(retryRequest, options, cancellationToken);
        }
    }

    private int GetSafeCurrentMessageIndex(ChatMessage[] request, ChatOptions? options)
    {
        // Fail closed for new or unclassified functions, independently of prompt instructions.
        if (options?.Tools?.Any(tool => tool.Name is not ("GetCurrentDateTime" or "RetrieveFinancialFacts"
            or "ProvideFinancialGuidance" or "ResearchExternalEvidence")) == true)
        {
            return -1;
        }

        var index = Array.FindLastIndex(request, message => message.Role == ChatRole.User);
        if (index < 0 || index != request.Length - 1)
        {
            // A tool call/result or continuation has already occurred during this turn.
            return -1;
        }

        var last = request[index];
        if (!ReferenceEquals(last, _activeUserMessage) &&
            (last.Contents.Count == 0 ||
                !last.Contents.SequenceEqual(_activeUserMessage.Contents, ReferenceEqualityComparer.Instance)))
        {
            return -1;
        }

        return last.Contents.All(content => content is TextContent or DataContent) ? index : -1;
    }

    private static bool IsTransient(int status, string? code)
    {
        return status is 408 or 500 or 502 or 503 or 504 ||
            (status == 429 && code is not ("insufficient_quota" or "billing_hard_limit_reached"));
    }

    private static (int Status, string? Code, string? Parameter) GetFailure(Exception failure)
    {
        if (failure is not ClientResultException provider)
        {
            return failure is HttpRequestException { StatusCode: { } httpStatus }
                ? ((int)httpStatus, null, null)
                : (0, null, null);
        }

        var status = provider.Status;
        if (status is not (400 or 429))
        {
            return (status, null, null);
        }

        try
        {
            var body = provider.GetRawResponse()?.Content;
            if (body is null || body.ToMemory().Length > 16_384)
            {
                return (status, null, null);
            }

            using var document = JsonDocument.Parse(body.ToMemory());
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("error", out var error) &&
                error.ValueKind == JsonValueKind.Object)
            {
                return (status, ReadString(error, "code"), ReadString(error, "param"));
            }
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or NotSupportedException)
        {
            // No structured provider evidence is available. Never inspect free-text errors.
        }

        return (status, null, null);
    }

    private static string? ReadString(JsonElement error, string property)
    {
        return error.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }
}
