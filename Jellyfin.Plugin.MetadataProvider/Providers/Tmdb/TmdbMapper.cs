using System.Globalization;
using Jellyfin.Plugin.MetadataProvider.DTOs.Tmdb;
using Jellyfin.Plugin.MetadataProvider.Models;

namespace Jellyfin.Plugin.MetadataProvider.Providers.Tmdb;

public sealed class TmdbMapper
{
    public static MetadataItem FromMovieSearch(TmdbMovieSearchResult dto)
    {
        var date = TmdbDateParser.ParseDate(dto.ReleaseDate);
        return new MetadataItem
        {
            ProviderName = TmdbConstants.ProviderName,
            ProviderId = dto.Id.ToString(CultureInfo.InvariantCulture),
            MediaType = MediaType.Movie,
            Name = dto.Title ?? dto.OriginalTitle ?? dto.Id.ToString(CultureInfo.InvariantCulture),
            OriginalTitle = dto.OriginalTitle,
            Overview = dto.Overview,
            PremiereDate = date,
            ProductionYear = date?.Year,
            CommunityRating = dto.VoteAverage.HasValue ? (float)dto.VoteAverage.Value : null,
            ProviderIds = new MetadataProviderIds { Tmdb = dto.Id.ToString(CultureInfo.InvariantCulture) },
            Images = BuildImages(dto.PosterPath, null)
        };
    }

    public static MetadataItem FromTvSearch(TmdbTvSearchResult dto)
    {
        var date = TmdbDateParser.ParseDate(dto.FirstAirDate);
        return new MetadataItem
        {
            ProviderName = TmdbConstants.ProviderName,
            ProviderId = dto.Id.ToString(CultureInfo.InvariantCulture),
            MediaType = MediaType.Series,
            Name = dto.Name ?? dto.OriginalName ?? dto.Id.ToString(CultureInfo.InvariantCulture),
            OriginalTitle = dto.OriginalName,
            Overview = dto.Overview,
            PremiereDate = date,
            ProductionYear = date?.Year,
            CommunityRating = dto.VoteAverage.HasValue ? (float)dto.VoteAverage.Value : null,
            ProviderIds = new MetadataProviderIds { Tmdb = dto.Id.ToString(CultureInfo.InvariantCulture) },
            Images = BuildImages(dto.PosterPath, null)
        };
    }

    public static MetadataItem FromCollectionSearch(TmdbCollectionSearchResult dto)
        => new()
        {
            ProviderName = TmdbConstants.ProviderName,
            ProviderId = dto.Id.ToString(CultureInfo.InvariantCulture),
            MediaType = MediaType.Collection,
            Name = dto.Name ?? dto.Id.ToString(CultureInfo.InvariantCulture),
            Overview = dto.Overview,
            ProviderIds = new MetadataProviderIds { Tmdb = dto.Id.ToString(CultureInfo.InvariantCulture) },
            Images = BuildImages(dto.PosterPath, null)
        };

    public static MetadataItem FromMovieDetail(TmdbMovieDetail dto, string country)
    {
        var date = TmdbDateParser.ParseDate(dto.ReleaseDate);
        return new MetadataItem
        {
            ProviderName = TmdbConstants.ProviderName,
            ProviderId = dto.Id.ToString(CultureInfo.InvariantCulture),
            MediaType = MediaType.Movie,
            Name = dto.Title ?? dto.OriginalTitle ?? dto.Id.ToString(CultureInfo.InvariantCulture),
            OriginalTitle = dto.OriginalTitle,
            Overview = dto.Overview,
            PremiereDate = date,
            ProductionYear = date?.Year,
            CommunityRating = dto.VoteAverage.HasValue ? (float)dto.VoteAverage.Value : null,
            OfficialRating = FindMovieCertification(dto.ReleaseDates, country),
            ProviderIds = new MetadataProviderIds { Tmdb = dto.Id.ToString(CultureInfo.InvariantCulture), Imdb = dto.ImdbId },
            Genres = dto.Genres.Where(g => !string.IsNullOrWhiteSpace(g.Name)).Select(g => new MetadataGenre { Name = g.Name! }).ToArray(),
            People = BuildPeople(dto.Credits),
            Images = BuildImages(dto.PosterPath, dto.BackdropPath)
        };
    }

    public static MetadataItem FromTvDetail(TmdbTvDetail dto, string country)
    {
        var date = TmdbDateParser.ParseDate(dto.FirstAirDate);
        return new MetadataItem
        {
            ProviderName = TmdbConstants.ProviderName,
            ProviderId = dto.Id.ToString(CultureInfo.InvariantCulture),
            MediaType = MediaType.Series,
            Name = dto.Name ?? dto.OriginalName ?? dto.Id.ToString(CultureInfo.InvariantCulture),
            OriginalTitle = dto.OriginalName,
            Overview = dto.Overview,
            PremiereDate = date,
            ProductionYear = date?.Year,
            CommunityRating = dto.VoteAverage.HasValue ? (float)dto.VoteAverage.Value : null,
            OfficialRating = FindTvRating(dto.ContentRatings, country),
            ProviderIds = new MetadataProviderIds { Tmdb = dto.Id.ToString(CultureInfo.InvariantCulture), Imdb = dto.ExternalIds?.ImdbId, Tvdb = dto.ExternalIds?.TvdbId?.ToString(CultureInfo.InvariantCulture) },
            Genres = dto.Genres.Where(g => !string.IsNullOrWhiteSpace(g.Name)).Select(g => new MetadataGenre { Name = g.Name! }).ToArray(),
            People = BuildPeople(dto.Credits),
            Images = BuildImages(dto.PosterPath, dto.BackdropPath)
        };
    }

    public static MetadataItem FromSeasonDetail(string seriesId, TmdbSeasonDetail dto)
    {
        var date = TmdbDateParser.ParseDate(dto.AirDate);
        return new MetadataItem
        {
            ProviderName = TmdbConstants.ProviderName,
            ProviderId = $"{seriesId}/season/{dto.SeasonNumber.ToString(CultureInfo.InvariantCulture)}",
            MediaType = MediaType.Season,
            Name = dto.Name ?? $"Season {dto.SeasonNumber.ToString(CultureInfo.InvariantCulture)}",
            Overview = dto.Overview,
            PremiereDate = date,
            ProductionYear = date?.Year,
            SeasonNumber = dto.SeasonNumber,
            ProviderIds = new MetadataProviderIds { Tmdb = seriesId },
            Images = BuildImages(dto.PosterPath, null)
        };
    }

    public static MetadataItem FromEpisodeDetail(string seriesId, TmdbEpisodeDetail dto)
    {
        var date = TmdbDateParser.ParseDate(dto.AirDate);
        return new MetadataItem
        {
            ProviderName = TmdbConstants.ProviderName,
            ProviderId = $"{seriesId}/season/{dto.SeasonNumber.ToString(CultureInfo.InvariantCulture)}/episode/{dto.EpisodeNumber.ToString(CultureInfo.InvariantCulture)}",
            MediaType = MediaType.Episode,
            Name = dto.Name ?? $"Episode {dto.EpisodeNumber.ToString(CultureInfo.InvariantCulture)}",
            Overview = dto.Overview,
            PremiereDate = date,
            ProductionYear = date?.Year,
            SeasonNumber = dto.SeasonNumber,
            EpisodeNumber = dto.EpisodeNumber,
            CommunityRating = dto.VoteAverage.HasValue ? (float)dto.VoteAverage.Value : null,
            ProviderIds = new MetadataProviderIds { Tmdb = seriesId },
            Images = BuildImages(null, dto.StillPath)
        };
    }

    public static MetadataItem FromCollectionDetail(TmdbCollectionDetail dto)
        => new()
        {
            ProviderName = TmdbConstants.ProviderName,
            ProviderId = dto.Id.ToString(CultureInfo.InvariantCulture),
            MediaType = MediaType.Collection,
            Name = dto.Name ?? dto.Id.ToString(CultureInfo.InvariantCulture),
            Overview = dto.Overview,
            ProviderIds = new MetadataProviderIds { Tmdb = dto.Id.ToString(CultureInfo.InvariantCulture) },
            Images = BuildImages(dto.PosterPath, dto.BackdropPath)
        };

    private static IReadOnlyList<MetadataImage> BuildImages(string? posterPath, string? backdropPath)
    {
        var images = new List<MetadataImage>();
        var poster = TmdbImageUrlBuilder.BuildImageUrl(posterPath);
        if (poster is not null)
        {
            images.Add(new MetadataImage { Type = "Primary", Url = poster });
        }

        var backdrop = TmdbImageUrlBuilder.BuildImageUrl(backdropPath);
        if (backdrop is not null)
        {
            images.Add(new MetadataImage { Type = "Backdrop", Url = backdrop });
        }

        return images;
    }

    private static IReadOnlyList<MetadataPerson> BuildPeople(TmdbCredits? credits)
    {
        if (credits is null)
        {
            return [];
        }

        var people = new List<MetadataPerson>();
        people.AddRange(credits.Cast.Where(c => !string.IsNullOrWhiteSpace(c.Name)).Take(30).Select(c => new MetadataPerson
        {
            Name = c.Name!,
            Type = "Actor",
            Role = c.Character,
            SortOrder = c.Order,
            ImageUrl = TmdbImageUrlBuilder.BuildImageUrl(c.ProfilePath, "w185")
        }));

        people.AddRange(credits.Crew.Where(c => !string.IsNullOrWhiteSpace(c.Name) && IsWantedCrew(c.Job)).Select(c => new MetadataPerson
        {
            Name = c.Name!,
            Type = c.Job!,
            ImageUrl = TmdbImageUrlBuilder.BuildImageUrl(c.ProfilePath, "w185")
        }));

        return people;
    }

    private static bool IsWantedCrew(string? job)
        => job is "Director" or "Writer" or "Screenplay" or "Producer";

    private static string? FindTvRating(TmdbContentRatingsResponse? ratings, string country)
        => ratings?.Results.FirstOrDefault(r => string.Equals(r.Country, country, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(r.Rating))?.Rating;

    private static string? FindMovieCertification(TmdbReleaseDatesResponse? ratings, string country)
        => ratings?.Results.FirstOrDefault(r => string.Equals(r.Country, country, StringComparison.OrdinalIgnoreCase))
            ?.ReleaseDates.FirstOrDefault(r => !string.IsNullOrWhiteSpace(r.Certification))?.Certification;
}
