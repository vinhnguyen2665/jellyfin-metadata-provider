using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Models;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Jellyfin;

public sealed class MultiBoxSetProvider : IRemoteMetadataProvider<BoxSet, BoxSetInfo>, IHasOrder
{
    private readonly MetadataAggregator _aggregator;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<MultiBoxSetProvider> _logger;

    public MultiBoxSetProvider(MetadataAggregator aggregator, IHttpClientFactory httpClientFactory, ILogger<MultiBoxSetProvider> logger)
    {
        _aggregator = aggregator;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public string Name => "MetadataProvider";

    public int Order => 1;

    public async Task<IEnumerable<RemoteSearchResult>> GetSearchResults(BoxSetInfo searchInfo, CancellationToken cancellationToken)
    {
        var request = new MetadataSearchRequest
        {
            MediaType = MediaType.Collection,
            Query = searchInfo.Name ?? string.Empty,
            Year = searchInfo.Year,
            Language = JellyfinMetadataMapper.GetLanguage(searchInfo),
            Country = searchInfo.MetadataCountryCode
        };

        var results = await _aggregator.SearchAsync(request, cancellationToken).ConfigureAwait(false);
        return results.Select(JellyfinMetadataMapper.ToRemoteSearchResult);
    }

    public async Task<MetadataResult<BoxSet>> GetMetadata(BoxSetInfo info, CancellationToken cancellationToken)
    {
        var language = JellyfinMetadataMapper.GetLanguage(info);
        var tmdbId = JellyfinMetadataMapper.TryGetTmdbId(info);
        var item = !string.IsNullOrWhiteSpace(tmdbId)
            ? await _aggregator.GetByProviderIdAsync(MediaType.Collection, "Tmdb", tmdbId, language, cancellationToken).ConfigureAwait(false)
            : (await _aggregator.SearchAsync(new MetadataSearchRequest { MediaType = MediaType.Collection, Query = info.Name ?? string.Empty, Year = info.Year, Language = language, Country = info.MetadataCountryCode }, cancellationToken).ConfigureAwait(false)).FirstOrDefault();

        if (item is null)
        {
            _logger.LogInformation("Metadata not found collection={Name}", info.Name);
            return new MetadataResult<BoxSet>();
        }

        var result = new MetadataResult<BoxSet> { HasMetadata = true, Item = new BoxSet() };
        JellyfinMetadataMapper.MapCommon(result.Item, item);
        return result;
    }

    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken)
        => _httpClientFactory.CreateClient().GetAsync(url, cancellationToken);
}
