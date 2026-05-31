using Jellyfin.Plugin.MetadataProvider;
using Jellyfin.Plugin.MetadataProvider.Models;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Providers;
using JellyfinProviderId = MediaBrowser.Model.Entities.MetadataProvider;
using ProviderMediaType = Jellyfin.Plugin.MetadataProvider.Models.MediaType;

namespace Jellyfin.Plugin.MetadataProvider.Jellyfin;

internal static class JellyfinMetadataMapper
{
    public static RemoteSearchResult ToRemoteSearchResult(MetadataItem item)
    {
        var result = new RemoteSearchResult
        {
            Name = item.Name,
            Overview = item.Overview,
            ProductionYear = item.ProductionYear,
            PremiereDate = item.PremiereDate,
            SearchProviderName = "MetadataProvider",
            ImageUrl = item.Images.FirstOrDefault(i => i.Type.Equals("Primary", StringComparison.OrdinalIgnoreCase))?.Url
        };

        AddProviderIds(result.ProviderIds, item);
        return result;
    }

    public static void MapCommon(BaseItem item, MetadataItem metadata)
    {
        item.Name = metadata.Name;
        item.OriginalTitle = metadata.OriginalTitle;
        item.Overview = metadata.Overview;
        item.ProductionYear = metadata.ProductionYear;
        item.PremiereDate = metadata.PremiereDate;
        item.CommunityRating = metadata.CommunityRating;
        item.OfficialRating = metadata.OfficialRating;
        item.Genres = metadata.Genres.Select(g => g.Name).ToArray();

        if (!string.IsNullOrWhiteSpace(metadata.ProviderIds.Tmdb))
        {
            item.SetProviderId(metadata.MediaType == ProviderMediaType.Collection ? JellyfinProviderId.TmdbCollection : JellyfinProviderId.Tmdb, metadata.ProviderIds.Tmdb);
        }

        if (!string.IsNullOrWhiteSpace(metadata.ProviderIds.Imdb))
        {
            item.SetProviderId(JellyfinProviderId.Imdb, metadata.ProviderIds.Imdb);
        }

        if (!string.IsNullOrWhiteSpace(metadata.ProviderIds.Tvdb))
        {
            item.SetProviderId(JellyfinProviderId.Tvdb, metadata.ProviderIds.Tvdb);
        }
    }

    public static void MapSeason(Season season, MetadataItem metadata)
    {
        MapCommon(season, metadata);
        season.IndexNumber = metadata.SeasonNumber;
    }

    public static void MapEpisode(Episode episode, MetadataItem metadata)
    {
        MapCommon(episode, metadata);
        episode.ParentIndexNumber = metadata.SeasonNumber;
        episode.IndexNumber = metadata.EpisodeNumber;
    }

    public static List<PersonInfo> ToPeople(MetadataItem item)
        => item.People.Select(p => new PersonInfo
        {
            Name = p.Name,
            Type = NormalizePersonType(p.Type),
            Role = p.Role,
            SortOrder = p.SortOrder,
            ImageUrl = p.ImageUrl
        }).ToList();

    public static string GetLanguage(ItemLookupInfo info)
        => string.IsNullOrWhiteSpace(info.MetadataLanguage)
            ? Plugin.Instance?.Configuration.Language ?? "vi-VN"
            : info.MetadataLanguage;

    public static string? TryGetTmdbId(ItemLookupInfo info)
    {
        if (info.ProviderIds.TryGetValue(JellyfinProviderId.Tmdb.ToString(), out var tmdbId))
        {
            return tmdbId;
        }

        if (info.ProviderIds.TryGetValue(JellyfinProviderId.TmdbCollection.ToString(), out tmdbId))
        {
            return tmdbId;
        }

        if (info.ProviderIds.TryGetValue("Tmdb", out tmdbId))
        {
            return tmdbId;
        }

        if (info.ProviderIds.TryGetValue("TheMovieDb", out tmdbId))
        {
            return tmdbId;
        }

        return null;
    }

    public static string? TryGetSeriesTmdbId(EpisodeInfo info)
        => TryGetProviderId(info.SeriesProviderIds, JellyfinProviderId.Tmdb.ToString())
            ?? TryGetProviderId(info.SeriesProviderIds, "Tmdb")
            ?? TryGetProviderId(info.SeriesProviderIds, "TheMovieDb")
            ?? TryGetTmdbId(info);

    public static string? TryGetSeriesTmdbId(SeasonInfo info)
        => TryGetProviderId(info.SeriesProviderIds, JellyfinProviderId.Tmdb.ToString())
            ?? TryGetProviderId(info.SeriesProviderIds, "Tmdb")
            ?? TryGetProviderId(info.SeriesProviderIds, "TheMovieDb")
            ?? TryGetTmdbId(info);

    public static string? TryGetImdbId(ItemLookupInfo info)
    {
        if (info.ProviderIds.TryGetValue(JellyfinProviderId.Imdb.ToString(), out var imdbId))
        {
            return imdbId;
        }

        if (info.ProviderIds.TryGetValue("Imdb", out imdbId))
        {
            return imdbId;
        }

        return null;
    }

    private static void AddProviderIds(IDictionary<string, string> providerIds, MetadataItem item)
    {
        if (!string.IsNullOrWhiteSpace(item.ProviderIds.Tmdb))
        {
            providerIds[item.MediaType == ProviderMediaType.Collection ? JellyfinProviderId.TmdbCollection.ToString() : JellyfinProviderId.Tmdb.ToString()] = item.ProviderIds.Tmdb;
        }

        if (!string.IsNullOrWhiteSpace(item.ProviderIds.Imdb))
        {
            providerIds[JellyfinProviderId.Imdb.ToString()] = item.ProviderIds.Imdb;
        }

        if (!string.IsNullOrWhiteSpace(item.ProviderIds.Tvdb))
        {
            providerIds[JellyfinProviderId.Tvdb.ToString()] = item.ProviderIds.Tvdb;
        }
    }

    private static string? TryGetProviderId(IReadOnlyDictionary<string, string>? providerIds, string key)
        => providerIds is not null && providerIds.TryGetValue(key, out var value) ? value : null;

    private static PersonKind NormalizePersonType(string type)
        => type switch
        {
            "Actor" => PersonKind.Actor,
            "Director" => PersonKind.Director,
            "Writer" or "Screenplay" => PersonKind.Writer,
            "Producer" => PersonKind.Producer,
            _ => PersonKind.Unknown
        };
}
