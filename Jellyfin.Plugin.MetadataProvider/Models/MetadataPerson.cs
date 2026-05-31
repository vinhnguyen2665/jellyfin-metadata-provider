namespace Jellyfin.Plugin.MetadataProvider.Models;

public sealed class MetadataPerson
{
    public required string Name { get; init; }

    public required string Type { get; init; }

    public string? Role { get; init; }

    public int? SortOrder { get; init; }

    public string? ImageUrl { get; init; }
}
