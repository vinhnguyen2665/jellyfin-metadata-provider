namespace Jellyfin.Plugin.MetadataProvider.Models;

public sealed class MetadataImage
{
    public required string Url { get; init; }

    public required string Type { get; init; }

    public string? Language { get; init; }

    public int? Width { get; init; }

    public int? Height { get; init; }
}
