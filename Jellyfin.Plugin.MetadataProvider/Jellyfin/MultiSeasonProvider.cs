using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Models;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Jellyfin;

public sealed class MultiSeasonProvider : IRemoteMetadataProvider<Season, SeasonInfo>, IHasOrder
{
    private readonly MetadataAggregator _aggregator;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<MultiSeasonProvider> _logger;

    public MultiSeasonProvider(MetadataAggregator aggregator, IHttpClientFactory httpClientFactory, ILogger<MultiSeasonProvider> logger)
    {
        _aggregator = aggregator;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public string Name => "MetadataProvider";

    public int Order => 1;

    public Task<IEnumerable<RemoteSearchResult>> GetSearchResults(SeasonInfo searchInfo, CancellationToken cancellationToken)
        => Task.FromResult<IEnumerable<RemoteSearchResult>>([]);

    public async Task<MetadataResult<Season>> GetMetadata(SeasonInfo info, CancellationToken cancellationToken)
    {
        var seriesTmdbId = JellyfinMetadataMapper.TryGetSeriesTmdbId(info);
        if (string.IsNullOrWhiteSpace(seriesTmdbId) || !info.IndexNumber.HasValue)
        {
            _logger.LogInformation("Metadata not found season={Name} seasonNumber={SeasonNumber}", info.Name, info.IndexNumber);
            return new MetadataResult<Season>();
        }

        var item = await _aggregator.GetByProviderIdAsync(
            MediaType.Season,
            "Tmdb",
            $"{seriesTmdbId}/{info.IndexNumber.Value}",
            JellyfinMetadataMapper.GetLanguage(info),
            cancellationToken).ConfigureAwait(false);

        if (item is null)
        {
            _logger.LogInformation("Metadata not found seriesTmdbId={SeriesTmdbId} seasonNumber={SeasonNumber}", seriesTmdbId, info.IndexNumber);
            return new MetadataResult<Season>();
        }

        var result = new MetadataResult<Season> { HasMetadata = true, Item = new Season() };
        JellyfinMetadataMapper.MapSeason(result.Item, item);
        return result;
    }

    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken)
        => _httpClientFactory.CreateClient().GetAsync(url, cancellationToken);
}
