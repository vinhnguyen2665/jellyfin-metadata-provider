namespace Jellyfin.Plugin.MetadataProvider.Models;

public sealed class MetadataItem
{
    public required string ProviderName { get; init; }

    public required string ProviderId { get; init; }

    public required MediaType MediaType { get; init; }

    public required string Name { get; init; }

    public string? OriginalTitle { get; init; }

    public string? Overview { get; init; }

    public int? ProductionYear { get; init; }

    public int? SeasonNumber { get; init; }

    public int? EpisodeNumber { get; init; }

    public DateTime? PremiereDate { get; init; }

    public float? CommunityRating { get; init; }

    public string? OfficialRating { get; init; }

    public MetadataProviderIds ProviderIds { get; init; } = new();

    public IReadOnlyList<MetadataGenre> Genres { get; init; } = [];

    public IReadOnlyList<MetadataPerson> People { get; init; } = [];

    public IReadOnlyList<MetadataImage> Images { get; init; } = [];
}
