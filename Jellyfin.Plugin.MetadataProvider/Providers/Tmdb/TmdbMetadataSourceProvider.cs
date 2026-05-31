using System.Globalization;
using Jellyfin.Plugin.MetadataProvider;
using Jellyfin.Plugin.MetadataProvider.Configuration;
using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Models;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Providers.Tmdb;

public sealed class TmdbMetadataSourceProvider : IMetadataSourceProvider
{
    private readonly TmdbClient _client;
    private readonly ILogger<TmdbMetadataSourceProvider> _logger;

    public TmdbMetadataSourceProvider(TmdbClient client, ILogger<TmdbMetadataSourceProvider> logger)
    {
        _client = client;
        _logger = logger;
    }

    public string Name => TmdbConstants.ProviderName;

    public bool IsEnabled => (Plugin.Instance?.Configuration ?? new PluginConfiguration()).IsTmdbValid();

    public bool Supports(MediaType type)
        => type is MediaType.Movie or MediaType.Series or MediaType.Season or MediaType.Episode or MediaType.Collection;

    public async Task<IReadOnlyList<MetadataItem>> SearchAsync(MetadataSearchRequest request, CancellationToken cancellationToken)
    {
        if (!Supports(request.MediaType) || string.IsNullOrWhiteSpace(request.Query))
        {
            return [];
        }

        return request.MediaType switch
        {
            MediaType.Movie => (await _client.SearchMovieAsync(request.Query, request.Year, request.Language, cancellationToken).ConfigureAwait(false))?.Results.Select(TmdbMapper.FromMovieSearch).ToArray() ?? [],
            MediaType.Series => (await _client.SearchTvAsync(request.Query, request.Year, request.Language, cancellationToken).ConfigureAwait(false))?.Results.Select(TmdbMapper.FromTvSearch).ToArray() ?? [],
            MediaType.Collection => (await _client.SearchCollectionAsync(request.Query, request.Language, cancellationToken).ConfigureAwait(false))?.Results.Select(TmdbMapper.FromCollectionSearch).ToArray() ?? [],
            _ => []
        };
    }

    public async Task<MetadataItem?> GetByProviderIdAsync(MediaType type, string providerId, string language, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration ?? new PluginConfiguration();
        if (!Supports(type))
        {
            _logger.LogInformation("TMDB does not support mediaType={MediaType}", type);
            return null;
        }

        return type switch
        {
            MediaType.Movie => await MapMovieAsync(providerId, language, config.Country, cancellationToken).ConfigureAwait(false),
            MediaType.Series => await MapSeriesAsync(providerId, language, config.Country, cancellationToken).ConfigureAwait(false),
            MediaType.Season => await MapSeasonAsync(providerId, language, cancellationToken).ConfigureAwait(false),
            MediaType.Episode => await MapEpisodeAsync(providerId, language, cancellationToken).ConfigureAwait(false),
            MediaType.Collection => await MapCollectionAsync(providerId, language, cancellationToken).ConfigureAwait(false),
            _ => null
        };
    }

    public async Task<MetadataItem?> FindByExternalIdAsync(string externalId, string externalSource, string language, CancellationToken cancellationToken)
    {
        var response = await _client.FindByExternalIdAsync(externalId, externalSource, language, cancellationToken).ConfigureAwait(false);
        var movie = response?.MovieResults.FirstOrDefault();
        if (movie is not null)
        {
            return await GetByProviderIdAsync(MediaType.Movie, movie.Id.ToString(CultureInfo.InvariantCulture), language, cancellationToken).ConfigureAwait(false);
        }

        var tv = response?.TvResults.FirstOrDefault();
        if (tv is not null)
        {
            return await GetByProviderIdAsync(MediaType.Series, tv.Id.ToString(CultureInfo.InvariantCulture), language, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }

    private async Task<MetadataItem?> MapMovieAsync(string providerId, string language, string country, CancellationToken cancellationToken)
    {
        var detail = await _client.GetMovieAsync(providerId, language, cancellationToken).ConfigureAwait(false);
        return detail is null ? null : TmdbMapper.FromMovieDetail(detail, country);
    }

    private async Task<MetadataItem?> MapSeriesAsync(string providerId, string language, string country, CancellationToken cancellationToken)
    {
        var detail = await _client.GetTvAsync(providerId, language, cancellationToken).ConfigureAwait(false);
        return detail is null ? null : TmdbMapper.FromTvDetail(detail, country);
    }

    private async Task<MetadataItem?> MapSeasonAsync(string providerId, string language, CancellationToken cancellationToken)
    {
        if (!TryParseSeasonProviderId(providerId, out var seriesId, out var seasonNumber))
        {
            return null;
        }

        var detail = await _client.GetSeasonAsync(seriesId, seasonNumber, language, cancellationToken).ConfigureAwait(false);
        return detail is null ? null : TmdbMapper.FromSeasonDetail(seriesId, detail);
    }

    private async Task<MetadataItem?> MapEpisodeAsync(string providerId, string language, CancellationToken cancellationToken)
    {
        if (!TryParseEpisodeProviderId(providerId, out var seriesId, out var seasonNumber, out var episodeNumber))
        {
            return null;
        }

        var season = await _client.GetSeasonAsync(seriesId, seasonNumber, language, cancellationToken).ConfigureAwait(false);
        var episode = season?.Episodes.FirstOrDefault(e => e.EpisodeNumber == episodeNumber);
        return episode is null ? null : TmdbMapper.FromEpisodeDetail(seriesId, episode);
    }

    private async Task<MetadataItem?> MapCollectionAsync(string providerId, string language, CancellationToken cancellationToken)
    {
        var detail = await _client.GetCollectionAsync(providerId, language, cancellationToken).ConfigureAwait(false);
        return detail is null ? null : TmdbMapper.FromCollectionDetail(detail);
    }

    private static bool TryParseSeasonProviderId(string value, out string seriesId, out int seasonNumber)
    {
        seriesId = string.Empty;
        seasonNumber = 0;
        var parts = value.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[1], CultureInfo.InvariantCulture, out seasonNumber))
        {
            return false;
        }

        seriesId = parts[0];
        return !string.IsNullOrWhiteSpace(seriesId);
    }

    private static bool TryParseEpisodeProviderId(string value, out string seriesId, out int seasonNumber, out int episodeNumber)
    {
        seriesId = string.Empty;
        seasonNumber = 0;
        episodeNumber = 0;
        var parts = value.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3 ||
            !int.TryParse(parts[1], CultureInfo.InvariantCulture, out seasonNumber) ||
            !int.TryParse(parts[2], CultureInfo.InvariantCulture, out episodeNumber))
        {
            return false;
        }

        seriesId = parts[0];
        return !string.IsNullOrWhiteSpace(seriesId);
    }
}
