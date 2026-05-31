using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Models;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Jellyfin;

public sealed class MultiSeriesProvider : IRemoteMetadataProvider<Series, SeriesInfo>, IHasOrder
{
    private readonly MetadataAggregator _aggregator;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<MultiSeriesProvider> _logger;

    public MultiSeriesProvider(MetadataAggregator aggregator, IHttpClientFactory httpClientFactory, ILogger<MultiSeriesProvider> logger)
    {
        _aggregator = aggregator;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public string Name => "MetadataProvider";

    public int Order => 1;

    public async Task<IEnumerable<RemoteSearchResult>> GetSearchResults(SeriesInfo searchInfo, CancellationToken cancellationToken)
    {
        var request = new MetadataSearchRequest
        {
            MediaType = MediaType.Series,
            Query = searchInfo.Name ?? string.Empty,
            Year = searchInfo.Year,
            Language = JellyfinMetadataMapper.GetLanguage(searchInfo),
            Country = searchInfo.MetadataCountryCode
        };

        var results = await _aggregator.SearchAsync(request, cancellationToken).ConfigureAwait(false);
        return results.Select(JellyfinMetadataMapper.ToRemoteSearchResult);
    }

    public async Task<MetadataResult<Series>> GetMetadata(SeriesInfo info, CancellationToken cancellationToken)
    {
        var language = JellyfinMetadataMapper.GetLanguage(info);
        var tmdbId = JellyfinMetadataMapper.TryGetTmdbId(info);
        var imdbId = JellyfinMetadataMapper.TryGetImdbId(info);
        var item = !string.IsNullOrWhiteSpace(tmdbId)
            ? await _aggregator.GetByProviderIdAsync(MediaType.Series, "Tmdb", tmdbId, language, cancellationToken).ConfigureAwait(false)
            : !string.IsNullOrWhiteSpace(imdbId)
                ? await _aggregator.FindByExternalIdAsync(imdbId, "imdb_id", language, cancellationToken).ConfigureAwait(false)
            : (await _aggregator.SearchAsync(new MetadataSearchRequest { MediaType = MediaType.Series, Query = info.Name ?? string.Empty, Year = info.Year, Language = language, Country = info.MetadataCountryCode }, cancellationToken).ConfigureAwait(false)).FirstOrDefault();

        if (item is null)
        {
            _logger.LogInformation("Metadata not found series={Name} year={Year}", info.Name, info.Year);
            return new MetadataResult<Series>();
        }

        var result = new MetadataResult<Series> { HasMetadata = true, Item = new Series() };
        JellyfinMetadataMapper.MapCommon(result.Item, item);
        foreach (var person in JellyfinMetadataMapper.ToPeople(item))
        {
            result.AddPerson(person);
        }

        return result;
    }

    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken)
        => _httpClientFactory.CreateClient().GetAsync(url, cancellationToken);
}
