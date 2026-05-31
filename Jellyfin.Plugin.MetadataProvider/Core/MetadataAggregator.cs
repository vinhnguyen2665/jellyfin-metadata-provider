using Jellyfin.Plugin.MetadataProvider;
using Jellyfin.Plugin.MetadataProvider.Models;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Core;

public sealed class MetadataAggregator
{
    private readonly IReadOnlyList<IMetadataSourceProvider> _providers;
    private readonly ILogger<MetadataAggregator> _logger;

    public MetadataAggregator(IEnumerable<IMetadataSourceProvider> providers, ILogger<MetadataAggregator> logger)
    {
        _providers = providers.ToArray();
        _logger = logger;
    }

    public async Task<IReadOnlyList<MetadataItem>> SearchAsync(MetadataSearchRequest request, CancellationToken cancellationToken)
    {
        var results = new List<MetadataItem>();

        foreach (var provider in GetEnabledProviders(request.MediaType))
        {
            try
            {
                _logger.LogInformation("Search query provider={Provider} mediaType={MediaType} query={Query} year={Year}", provider.Name, request.MediaType, request.Query, request.Year);
                var providerResults = await provider.SearchAsync(request, cancellationToken).ConfigureAwait(false);
                results.AddRange(providerResults);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Provider {Provider} failed to search metadata for {Query}", provider.Name, request.Query);
            }
        }

        return Deduplicate(results);
    }

    public async Task<MetadataItem?> GetByProviderIdAsync(MediaType type, string providerNameOrId, string providerId, string language, CancellationToken cancellationToken)
    {
        foreach (var provider in GetEnabledProviders(type).Where(p => string.Equals(p.Name, providerNameOrId, StringComparison.OrdinalIgnoreCase) || (providerNameOrId.Equals("tmdb", StringComparison.OrdinalIgnoreCase) && p.Name.Equals("Tmdb", StringComparison.OrdinalIgnoreCase))))
        {
            try
            {
                var item = await provider.GetByProviderIdAsync(type, providerId, language, cancellationToken).ConfigureAwait(false);
                if (item is not null)
                {
                    _logger.LogInformation("Mapping result provider={Provider} providerId={ProviderId} mediaType={MediaType}", provider.Name, providerId, type);
                    return item;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Provider {Provider} failed to get metadata id={ProviderId}", provider.Name, providerId);
            }
        }

        _logger.LogInformation("Metadata not found mediaType={MediaType} providerId={ProviderId}", type, providerId);
        return null;
    }

    public async Task<MetadataItem?> FindByExternalIdAsync(string externalId, string externalSource, string language, CancellationToken cancellationToken)
    {
        foreach (var provider in _providers.Where(p => p.IsEnabled))
        {
            try
            {
                var item = await provider.FindByExternalIdAsync(externalId, externalSource, language, cancellationToken).ConfigureAwait(false);
                if (item is not null)
                {
                    return item;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Provider {Provider} failed to find externalId={ExternalId} source={ExternalSource}", provider.Name, externalId, externalSource);
            }
        }

        return null;
    }

    private IEnumerable<IMetadataSourceProvider> GetEnabledProviders(MediaType mediaType)
    {
        var configuredOrder = GetConfiguredProviderOrder();
        return _providers
            .Where(p => p.IsEnabled && p.Supports(mediaType))
            .OrderBy(p => GetProviderOrder(p.Name, configuredOrder))
            .ThenBy(p => p.Name, StringComparer.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<string> GetConfiguredProviderOrder()
    {
        try
        {
            var pluginType = Type.GetType("Jellyfin.Plugin.MetadataProvider.Plugin, Jellyfin.Plugin.MetadataProvider", throwOnError: false);
            var instance = pluginType?.GetProperty("Instance")?.GetValue(null);
            var configuration = instance?.GetType().GetProperty("Configuration")?.GetValue(instance);
            return configuration?.GetType().GetProperty("ProviderOrder")?.GetValue(configuration) as IReadOnlyList<string> ?? [];
        }
        catch (FileNotFoundException)
        {
            return [];
        }
        catch (FileLoadException)
        {
            return [];
        }
    }

    private static int GetProviderOrder(string providerName, IReadOnlyList<string> configuredOrder)
    {
        for (var i = 0; i < configuredOrder.Count; i++)
        {
            if (string.Equals(configuredOrder[i], providerName, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return int.MaxValue;
    }

    private static IReadOnlyList<MetadataItem> Deduplicate(IEnumerable<MetadataItem> results)
        => results
            .GroupBy(r => $"{r.ProviderName}:{r.ProviderId}", StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToArray();
}
