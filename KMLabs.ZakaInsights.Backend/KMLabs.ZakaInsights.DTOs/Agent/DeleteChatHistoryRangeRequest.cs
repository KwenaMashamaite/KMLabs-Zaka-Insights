namespace KMLabs.ZakaInsights.DTOs.Agent;

/// <summary>The confirmed inclusive dates and the time zone used to match saved chat activity.</summary>
public sealed class DeleteChatHistoryRangeRequest
{
    /// <summary>The first local calendar date, included in the match.</summary>
    public DateOnly StartDate { get; init; }

    /// <summary>The last local calendar date, included in the match.</summary>
    public DateOnly EndDate { get; init; }

    /// <summary>The time-zone identifier displayed before confirmation.</summary>
    public string? TimeZoneId { get; init; }

    /// <summary>Whether the user confirmed permanent deletion of the displayed scope.</summary>
    public bool Confirmed { get; init; }
}
