using Jellyfin.Plugin.MetadataProvider.Models;

namespace Jellyfin.Plugin.MetadataProvider.Core;

public interface IMetadataSourceProvider
{
    string Name { get; }

    bool IsEnabled { get; }

    bool Supports(MediaType type);

    Task<IReadOnlyList<MetadataItem>> SearchAsync(
        MetadataSearchRequest request,
        CancellationToken cancellationToken);

    Task<MetadataItem?> GetByProviderIdAsync(
        MediaType type,
        string providerId,
        string language,
        CancellationToken cancellationToken);

    Task<MetadataItem?> FindByExternalIdAsync(
        string externalId,
        string externalSource,
        string language,
        CancellationToken cancellationToken);
}
