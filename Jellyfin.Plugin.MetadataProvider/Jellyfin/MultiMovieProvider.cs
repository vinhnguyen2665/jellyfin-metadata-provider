using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Models;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Jellyfin;

public sealed class MultiMovieProvider : IRemoteMetadataProvider<Movie, MovieInfo>, IHasOrder
{
    private readonly MetadataAggregator _aggregator;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<MultiMovieProvider> _logger;

    public MultiMovieProvider(MetadataAggregator aggregator, IHttpClientFactory httpClientFactory, ILogger<MultiMovieProvider> logger)
    {
        _aggregator = aggregator;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public string Name => "MetadataProvider";

    public int Order => 1;

    public async Task<IEnumerable<RemoteSearchResult>> GetSearchResults(MovieInfo searchInfo, CancellationToken cancellationToken)
    {
        var request = new MetadataSearchRequest
        {
            MediaType = MediaType.Movie,
            Query = searchInfo.Name ?? string.Empty,
            Year = searchInfo.Year,
            Language = JellyfinMetadataMapper.GetLanguage(searchInfo),
            Country = searchInfo.MetadataCountryCode
        };

        var results = await _aggregator.SearchAsync(request, cancellationToken).ConfigureAwait(false);
        return results.Select(JellyfinMetadataMapper.ToRemoteSearchResult);
    }

    public async Task<MetadataResult<Movie>> GetMetadata(MovieInfo info, CancellationToken cancellationToken)
    {
        var language = JellyfinMetadataMapper.GetLanguage(info);
        var tmdbId = JellyfinMetadataMapper.TryGetTmdbId(info);
        var imdbId = JellyfinMetadataMapper.TryGetImdbId(info);
        var item = !string.IsNullOrWhiteSpace(tmdbId)
            ? await _aggregator.GetByProviderIdAsync(MediaType.Movie, "Tmdb", tmdbId, language, cancellationToken).ConfigureAwait(false)
            : !string.IsNullOrWhiteSpace(imdbId)
                ? await _aggregator.FindByExternalIdAsync(imdbId, "imdb_id", language, cancellationToken).ConfigureAwait(false)
            : (await _aggregator.SearchAsync(new MetadataSearchRequest { MediaType = MediaType.Movie, Query = info.Name ?? string.Empty, Year = info.Year, Language = language, Country = info.MetadataCountryCode }, cancellationToken).ConfigureAwait(false)).FirstOrDefault();

        if (item is null)
        {
            _logger.LogInformation("Metadata not found movie={Name} year={Year}", info.Name, info.Year);
            return new MetadataResult<Movie>();
        }

        var result = new MetadataResult<Movie> { HasMetadata = true, Item = new Movie() };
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
