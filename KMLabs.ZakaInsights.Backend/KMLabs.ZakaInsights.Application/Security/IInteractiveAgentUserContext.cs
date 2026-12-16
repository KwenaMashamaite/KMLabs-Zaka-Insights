namespace KMLabs.ZakaInsights.Application.Security;

/// <summary>Identifies an authenticated interactive request without accepting an impersonated job scope.</summary>
public interface IInteractiveAgentUserContext
{
    /// <summary>Gets the request principal's identifier, or null when no interactive principal is authenticated.</summary>
    string? AuthenticatedUserId { get; }
}
