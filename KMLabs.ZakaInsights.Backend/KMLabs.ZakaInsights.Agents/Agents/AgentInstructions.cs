namespace KMLabs.ZakaInsights.Agents.Agents;

/// <summary>
/// Loads embedded instruction documents used to keep each agent's responsibilities isolated.
/// </summary>
internal static class AgentInstructions
{
    /// <summary>
    /// Loads one embedded instruction document by its unique file-name suffix.
    /// </summary>
    /// <param name="fileName">The embedded instruction file name.</param>
    /// <returns>The complete instruction text.</returns>
    public static string Load(string fileName)
    {
        var assembly = typeof(AgentInstructions).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .Single(name => name.EndsWith(fileName, StringComparison.Ordinal));

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Embedded agent instructions '{fileName}' were not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
