namespace Jellyfin.Plugin.MetadataProvider.Models;

public sealed class MetadataProviderIds
{
    public string? Tmdb { get; init; }

    public string? Imdb { get; init; }

    public string? Tvdb { get; init; }

    public string? Omdb { get; init; }

    public Dictionary<string, string> Additional { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
