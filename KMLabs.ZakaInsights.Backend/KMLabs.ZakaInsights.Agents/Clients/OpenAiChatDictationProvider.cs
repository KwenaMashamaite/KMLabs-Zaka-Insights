using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Options;
using Microsoft.Extensions.Options;
using OpenAI;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace KMLabs.ZakaInsights.Agents.Clients;

/// <summary>Uses the existing OpenAI provider configuration for chat-only transcription.</summary>
public sealed class OpenAiChatDictationProvider : IChatDictationProvider
{
    private readonly IOptionsMonitor<AgentOptions> _agents;
    private readonly IOptionsMonitor<ChatDictationOptions> _dictation;

    /// <summary>Creates a transcription provider that shares the app's existing provider settings.</summary>
    /// <param name="agents">Existing configured AI provider settings.</param>
    /// <param name="dictation">Host policy and transcription model selection.</param>
    public OpenAiChatDictationProvider(IOptionsMonitor<AgentOptions> agents, IOptionsMonitor<ChatDictationOptions> dictation)
    {
        _agents = agents;
        _dictation = dictation;
    }

    /// <inheritdoc />
    public bool IsAvailable => SupportsDictation(_agents.CurrentValue, _dictation.CurrentValue);

    /// <inheritdoc />
    public async Task<string> TranscribeAsync(Stream recording, CancellationToken ct)
    {
        var agents = _agents.CurrentValue;
        var dictation = _dictation.CurrentValue;
        if (!SupportsDictation(agents, dictation))
        {
            throw new InvalidOperationException("Chat dictation is unavailable.");
        }

        var options = new OpenAIClientOptions { RetryPolicy = new ClientRetryPolicy(0) };
        if (!string.IsNullOrWhiteSpace(agents.OpenAI.BaseUrl))
        {
            options.Endpoint = new Uri(agents.OpenAI.BaseUrl);
        }

        var client = new OpenAIClient(new ApiKeyCredential(agents.OpenAI.ApiKey), options)
            .GetAudioClient(dictation.Model);
        var result = await client.TranscribeAudioAsync(recording, "chat-dictation.wav", null, ct);
        return result.Value.Text?.Trim() ?? string.Empty;
    }

    private static bool SupportsDictation(AgentOptions agents, ChatDictationOptions dictation)
    {
        return dictation.Enabled && string.Equals(agents.Provider, "OpenAI", StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(agents.OpenAI.ApiKey) && !string.IsNullOrWhiteSpace(dictation.Model);
    }
}
