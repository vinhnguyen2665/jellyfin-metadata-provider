using System.Net;
using System.Net.Http.Headers;
using System.Globalization;
using Jellyfin.Plugin.MetadataProvider;
using System.Text.Json;
using Jellyfin.Plugin.MetadataProvider.Configuration;
using Jellyfin.Plugin.MetadataProvider.DTOs.Tmdb;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Providers.Tmdb;

public sealed class TmdbClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly ILogger<TmdbClient> _logger;

    public TmdbClient(IHttpClientFactory httpClientFactory, IMemoryCache cache, ILogger<TmdbClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _logger = logger;
    }

    public Task<TmdbPagedResponse<TmdbMovieSearchResult>?> SearchMovieAsync(string query, int? year, string language, CancellationToken cancellationToken)
        => GetAsync<TmdbPagedResponse<TmdbMovieSearchResult>>(BuildUrl("search/movie", ("query", query), ("year", year?.ToString(CultureInfo.InvariantCulture)), ("language", language)), cancellationToken);

    public Task<TmdbMovieDetail?> GetMovieAsync(string id, string language, CancellationToken cancellationToken)
        => GetAsync<TmdbMovieDetail>(BuildUrl($"movie/{id}", ("language", language), ("append_to_response", "credits,external_ids,images,release_dates")), cancellationToken);

    public Task<TmdbPagedResponse<TmdbTvSearchResult>?> SearchTvAsync(string query, int? year, string language, CancellationToken cancellationToken)
        => GetAsync<TmdbPagedResponse<TmdbTvSearchResult>>(BuildUrl("search/tv", ("query", query), ("first_air_date_year", year?.ToString(CultureInfo.InvariantCulture)), ("language", language)), cancellationToken);

    public Task<TmdbTvDetail?> GetTvAsync(string id, string language, CancellationToken cancellationToken)
        => GetAsync<TmdbTvDetail>(BuildUrl($"tv/{id}", ("language", language), ("append_to_response", "credits,external_ids,images,content_ratings")), cancellationToken);

    public Task<TmdbSeasonDetail?> GetSeasonAsync(string seriesId, int seasonNumber, string language, CancellationToken cancellationToken)
        => GetAsync<TmdbSeasonDetail>(BuildUrl($"tv/{seriesId}/season/{seasonNumber.ToString(CultureInfo.InvariantCulture)}", ("language", language)), cancellationToken);

    public Task<TmdbPagedResponse<TmdbCollectionSearchResult>?> SearchCollectionAsync(string query, string language, CancellationToken cancellationToken)
        => GetAsync<TmdbPagedResponse<TmdbCollectionSearchResult>>(BuildUrl("search/collection", ("query", query), ("language", language)), cancellationToken);

    public Task<TmdbCollectionDetail?> GetCollectionAsync(string id, string language, CancellationToken cancellationToken)
        => GetAsync<TmdbCollectionDetail>(BuildUrl($"collection/{id}", ("language", language)), cancellationToken);

    public Task<TmdbFindResponse?> FindByExternalIdAsync(string externalId, string externalSource, string language, CancellationToken cancellationToken)
        => GetAsync<TmdbFindResponse>(BuildUrl($"find/{Uri.EscapeDataString(externalId)}", ("external_source", externalSource), ("language", language)), cancellationToken);

    private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration ?? new PluginConfiguration();
        if (!config.IsTmdbValid())
        {
            _logger.LogWarning("TMDB config invalid or provider disabled");
            return default;
        }

        var cacheKey = $"tmdb:{typeof(T).Name}:{url}";
        if (_cache.TryGetValue(cacheKey, out T? cached))
        {
            return cached;
        }

        var client = _httpClientFactory.CreateClient(TmdbConstants.HttpClientName);
        client.Timeout = TimeSpan.FromSeconds(Math.Clamp(config.HttpTimeoutSeconds, 15, 30));

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.TmdbBearerToken);
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
                _logger.LogInformation("TMDB response status={StatusCode} url={Url}", (int)response.StatusCode, url);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return default;
                }

                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    _logger.LogWarning("TMDB authorization failed status={StatusCode}. Check the TMDB Bearer Token configuration.", (int)response.StatusCode);
                    return default;
                }

                if (IsRetryable(response.StatusCode) && attempt < 3)
                {
                    await DelayBeforeRetryAsync(response, attempt, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                response.EnsureSuccessStatusCode();
                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                var result = await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, cancellationToken).ConfigureAwait(false);
                _cache.Set(cacheKey, result, TimeSpan.FromMinutes(Math.Max(1, config.CacheMinutes)));
                return result;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (HttpRequestException ex) when (attempt < 3)
            {
                _logger.LogWarning(ex, "TMDB API rate/error attempt={Attempt} url={Url}", attempt, url);
                await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken).ConfigureAwait(false);
            }
        }

        return default;
    }

    private static bool IsRetryable(HttpStatusCode statusCode)
        => statusCode == HttpStatusCode.TooManyRequests || (int)statusCode >= 500;

    private static async Task DelayBeforeRetryAsync(HttpResponseMessage response, int attempt, CancellationToken cancellationToken)
    {
        var delay = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromMilliseconds(300 * attempt);
        await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
    }

    private static string BuildUrl(string path, params (string Name, string? Value)[] query)
    {
        var values = query.Where(q => !string.IsNullOrWhiteSpace(q.Value))
            .Select(q => $"{Uri.EscapeDataString(q.Name)}={Uri.EscapeDataString(q.Value!)}");
        return $"{path}?{string.Join("&", values)}";
    }
}
