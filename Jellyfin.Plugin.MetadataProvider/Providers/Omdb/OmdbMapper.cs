using System.Globalization;
using Jellyfin.Plugin.MetadataProvider.DTOs.Omdb;
using Jellyfin.Plugin.MetadataProvider.Models;

namespace Jellyfin.Plugin.MetadataProvider.Providers.Omdb;

public static class OmdbMapper
{
    public static MetadataItem FromSearch(OmdbSearchResult dto, MediaType requestedType)
    {
        var mediaType = MapMediaType(dto.Type, requestedType);
        return new MetadataItem
        {
            ProviderName = OmdbConstants.ProviderName,
            ProviderId = dto.ImdbId ?? dto.Title ?? string.Empty,
            MediaType = mediaType,
            Name = dto.Title ?? dto.ImdbId ?? string.Empty,
            ProductionYear = ParseYear(dto.Year),
            ProviderIds = new MetadataProviderIds { Imdb = dto.ImdbId },
            Images = BuildImages(dto.Poster)
        };
    }

    public static MetadataItem FromDetail(OmdbItemResponse dto, MediaType requestedType)
    {
        var mediaType = MapMediaType(dto.Type, requestedType);
        return new MetadataItem
        {
            ProviderName = OmdbConstants.ProviderName,
            ProviderId = dto.ImdbId ?? dto.Title ?? string.Empty,
            MediaType = mediaType,
            Name = dto.Title ?? dto.ImdbId ?? string.Empty,
            Overview = Clean(dto.Plot),
            ProductionYear = ParseYear(dto.Year),
            PremiereDate = ParseReleased(dto.Released),
            CommunityRating = ParseRating(dto.ImdbRating),
            OfficialRating = Clean(dto.Rated),
            ProviderIds = new MetadataProviderIds { Imdb = dto.ImdbId },
            Genres = SplitNames(dto.Genre).Select(g => new MetadataGenre { Name = g }).ToArray(),
            People = BuildPeople(dto),
            Images = BuildImages(dto.Poster)
        };
    }

    public static int? ParseYear(string? year)
    {
        if (string.IsNullOrWhiteSpace(year) || year.Length < 4)
        {
            return null;
        }

        return int.TryParse(year[..4], NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;
    }

    public static DateTime? ParseReleased(string? released)
    {
        if (string.IsNullOrWhiteSpace(released) || released.Equals("N/A", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return DateTime.TryParseExact(released, "dd MMM yyyy", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed)
            ? DateTime.SpecifyKind(parsed, DateTimeKind.Utc)
            : null;
    }

    private static MediaType MapMediaType(string? omdbType, MediaType requestedType)
        => omdbType?.ToLowerInvariant() switch
        {
            "movie" => MediaType.Movie,
            "series" => MediaType.Series,
            "episode" => MediaType.Episode,
            _ => requestedType
        };

    private static float? ParseRating(string? rating)
        => float.TryParse(rating, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) ? parsed : null;

    private static IReadOnlyList<MetadataImage> BuildImages(string? poster)
    {
        var clean = Clean(poster);
        return clean is null ? [] : [new MetadataImage { Type = "Primary", Url = clean }];
    }

    private static IReadOnlyList<MetadataPerson> BuildPeople(OmdbItemResponse dto)
    {
        var people = new List<MetadataPerson>();
        people.AddRange(SplitNames(dto.Actors).Select((name, index) => new MetadataPerson { Name = name, Type = "Actor", SortOrder = index }));
        people.AddRange(SplitNames(dto.Director).Select(name => new MetadataPerson { Name = name, Type = "Director" }));
        people.AddRange(SplitNames(dto.Writer).Select(name => new MetadataPerson { Name = name, Type = "Writer" }));
        return people;
    }

    private static IReadOnlyList<string> SplitNames(string? value)
        => Clean(value)?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [];

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) || value.Equals("N/A", StringComparison.OrdinalIgnoreCase) ? null : value;
}
