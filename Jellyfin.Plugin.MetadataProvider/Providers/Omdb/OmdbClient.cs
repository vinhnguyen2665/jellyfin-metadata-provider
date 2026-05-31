using System.Globalization;
using System.Net;
using System.Text.Json;
using Jellyfin.Plugin.MetadataProvider;
using Jellyfin.Plugin.MetadataProvider.Configuration;
using Jellyfin.Plugin.MetadataProvider.DTOs.Omdb;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Providers.Omdb;

public sealed class OmdbClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly ILogger<OmdbClient> _logger;

    public OmdbClient(IHttpClientFactory httpClientFactory, IMemoryCache cache, ILogger<OmdbClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _logger = logger;
    }

    public Task<OmdbSearchResponse?> SearchAsync(string query, int? year, string omdbType, CancellationToken cancellationToken)
        => GetAsync<OmdbSearchResponse>("search", BuildQuery(("s", query), ("y", year?.ToString(CultureInfo.InvariantCulture)), ("type", omdbType)), cancellationToken);

    public Task<OmdbItemResponse?> GetByImdbIdAsync(string imdbId, string? omdbType, CancellationToken cancellationToken)
        => GetAsync<OmdbItemResponse>("detail", BuildQuery(("i", imdbId), ("type", omdbType), ("plot", "full")), cancellationToken);

    private async Task<T?> GetAsync<T>(string operationName, string query, CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration ?? new PluginConfiguration();
        if (!config.IsOmdbValid())
        {
            _logger.LogWarning("OMDb config invalid or provider disabled");
            return default;
        }

        var cacheKey = $"omdb:{typeof(T).Name}:{query}";
        if (_cache.TryGetValue(cacheKey, out T? cached))
        {
            return cached;
        }

        var client = _httpClientFactory.CreateClient(OmdbConstants.HttpClientName);
        client.Timeout = TimeSpan.FromSeconds(Math.Clamp(config.HttpTimeoutSeconds, 15, 30));
        var url = $"?apikey={Uri.EscapeDataString(config.OmdbApiKey)}&{query}";

        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
                _logger.LogInformation("OMDb response status={StatusCode} operation={Operation}", (int)response.StatusCode, operationName);

                if (IsRetryable(response.StatusCode) && attempt < 3)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(300 * attempt), cancellationToken).ConfigureAwait(false);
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
                _logger.LogWarning(ex, "OMDb API rate/error attempt={Attempt} operation={Operation}", attempt, operationName);
                await Task.Delay(TimeSpan.FromMilliseconds(250 * attempt), cancellationToken).ConfigureAwait(false);
            }
        }

        return default;
    }

    private static bool IsRetryable(HttpStatusCode statusCode)
        => statusCode == HttpStatusCode.TooManyRequests || (int)statusCode >= 500;

    private static string BuildQuery(params (string Name, string? Value)[] query)
        => string.Join("&", query.Where(q => !string.IsNullOrWhiteSpace(q.Value)).Select(q => $"{Uri.EscapeDataString(q.Name)}={Uri.EscapeDataString(q.Value!)}"));
}
