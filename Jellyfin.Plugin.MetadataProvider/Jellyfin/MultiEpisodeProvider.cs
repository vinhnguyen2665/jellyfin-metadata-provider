using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Models;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Jellyfin;

public sealed class MultiEpisodeProvider : IRemoteMetadataProvider<Episode, EpisodeInfo>, IHasOrder
{
    private readonly MetadataAggregator _aggregator;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<MultiEpisodeProvider> _logger;

    public MultiEpisodeProvider(MetadataAggregator aggregator, IHttpClientFactory httpClientFactory, ILogger<MultiEpisodeProvider> logger)
    {
        _aggregator = aggregator;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public string Name => "MetadataProvider";

    public int Order => 1;

    public Task<IEnumerable<RemoteSearchResult>> GetSearchResults(EpisodeInfo searchInfo, CancellationToken cancellationToken)
        => Task.FromResult<IEnumerable<RemoteSearchResult>>([]);

    public async Task<MetadataResult<Episode>> GetMetadata(EpisodeInfo info, CancellationToken cancellationToken)
    {
        var seriesTmdbId = JellyfinMetadataMapper.TryGetSeriesTmdbId(info);
        if (string.IsNullOrWhiteSpace(seriesTmdbId) || !info.ParentIndexNumber.HasValue || !info.IndexNumber.HasValue)
        {
            _logger.LogInformation(
                "Metadata not found episode={Name} seasonNumber={SeasonNumber} episodeNumber={EpisodeNumber}",
                info.Name,
                info.ParentIndexNumber,
                info.IndexNumber);
            return new MetadataResult<Episode>();
        }

        var item = await _aggregator.GetByProviderIdAsync(
            MediaType.Episode,
            "Tmdb",
            $"{seriesTmdbId}/{info.ParentIndexNumber.Value}/{info.IndexNumber.Value}",
            JellyfinMetadataMapper.GetLanguage(info),
            cancellationToken).ConfigureAwait(false);

        if (item is null)
        {
            _logger.LogInformation(
                "Metadata not found seriesTmdbId={SeriesTmdbId} seasonNumber={SeasonNumber} episodeNumber={EpisodeNumber}",
                seriesTmdbId,
                info.ParentIndexNumber,
                info.IndexNumber);
            return new MetadataResult<Episode>();
        }

        var result = new MetadataResult<Episode> { HasMetadata = true, Item = new Episode() };
        JellyfinMetadataMapper.MapEpisode(result.Item, item);
        return result;
    }

    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken)
        => _httpClientFactory.CreateClient().GetAsync(url, cancellationToken);
}
