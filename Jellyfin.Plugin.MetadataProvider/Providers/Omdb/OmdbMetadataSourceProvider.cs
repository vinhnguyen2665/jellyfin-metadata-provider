using Jellyfin.Plugin.MetadataProvider;
using Jellyfin.Plugin.MetadataProvider.Configuration;
using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Models;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Providers.Omdb;

public sealed class OmdbMetadataSourceProvider : IMetadataSourceProvider
{
    private readonly OmdbClient _client;
    private readonly ILogger<OmdbMetadataSourceProvider> _logger;

    public OmdbMetadataSourceProvider(OmdbClient client, ILogger<OmdbMetadataSourceProvider> logger)
    {
        _client = client;
        _logger = logger;
    }

    public string Name => OmdbConstants.ProviderName;

    public bool IsEnabled => (Plugin.Instance?.Configuration ?? new PluginConfiguration()).IsOmdbValid();

    public bool Supports(MediaType type)
        => type is MediaType.Movie or MediaType.Series or MediaType.Episode;

    public async Task<IReadOnlyList<MetadataItem>> SearchAsync(MetadataSearchRequest request, CancellationToken cancellationToken)
    {
        if (!Supports(request.MediaType) || string.IsNullOrWhiteSpace(request.Query))
        {
            return [];
        }

        var response = await _client.SearchAsync(request.Query, request.Year, ToOmdbType(request.MediaType), cancellationToken).ConfigureAwait(false);
        if (!IsTrue(response?.Response))
        {
            _logger.LogInformation("OMDb metadata not found query={Query} error={Error}", request.Query, response?.Error);
            return [];
        }

        return response!.Search
            .Where(r => !string.IsNullOrWhiteSpace(r.ImdbId))
            .Select(r => OmdbMapper.FromSearch(r, request.MediaType))
            .ToArray();
    }

    public async Task<MetadataItem?> GetByProviderIdAsync(MediaType type, string providerId, string language, CancellationToken cancellationToken)
    {
        if (!Supports(type))
        {
            return null;
        }

        var response = await _client.GetByImdbIdAsync(providerId, ToOmdbType(type), cancellationToken).ConfigureAwait(false);
        if (!IsTrue(response?.Response))
        {
            _logger.LogInformation("OMDb metadata not found providerId={ProviderId} error={Error}", providerId, response?.Error);
            return null;
        }

        return OmdbMapper.FromDetail(response!, type);
    }

    public async Task<MetadataItem?> FindByExternalIdAsync(string externalId, string externalSource, string language, CancellationToken cancellationToken)
    {
        if (!externalSource.Equals("imdb_id", StringComparison.OrdinalIgnoreCase) && !externalSource.Equals("imdb", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var response = await _client.GetByImdbIdAsync(externalId, null, cancellationToken).ConfigureAwait(false);
        if (!IsTrue(response?.Response))
        {
            _logger.LogInformation("OMDb metadata not found externalId={ExternalId} error={Error}", externalId, response?.Error);
            return null;
        }

        return OmdbMapper.FromDetail(response!, MediaType.Movie);
    }

    private static bool IsTrue(string? value)
        => value?.Equals("True", StringComparison.OrdinalIgnoreCase) == true;

    private static string ToOmdbType(MediaType type)
        => type switch
        {
            MediaType.Series => "series",
            MediaType.Episode => "episode",
            _ => "movie"
        };
}
