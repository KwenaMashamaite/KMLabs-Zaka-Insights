namespace KMLabs.ZakaInsights.Application.Models;

/// <summary>
/// Represents generated file content and its delivery metadata.
/// </summary>
/// <param name="FileName">The suggested file name.</param>
/// <param name="ContentType">The MIME type of the file content.</param>
/// <param name="Content">The generated file bytes.</param>
public sealed record GeneratedDocument(string FileName, string ContentType, byte[] Content);
