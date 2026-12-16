namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>The outcome of deleting owned saved chats within an activity range.</summary>
public sealed class DeleteChatHistoryRangeResult
{
    /// <summary>The actual number of retained conversations deleted.</summary>
    [System.Text.Json.Serialization.JsonRequired]
    public int DeletedCount { get; init; }
}
