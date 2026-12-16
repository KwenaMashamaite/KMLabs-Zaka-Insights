namespace KMLabs.ZakaInsights.Web.Features.Privacy.Models;

internal sealed record PrivacyPolicyDocument(
    string Title,
    int Version,
    string LastUpdated,
    string LastUpdatedLabel,
    string RegistrationDisclosure,
    string SupportEmail,
    IReadOnlyList<PrivacyPolicySection> Sections);
