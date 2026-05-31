using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Jellyfin.Plugin.MetadataProvider.Tests;

public sealed class MetadataAggregatorTests
{
    [Fact]
    public async Task SearchAsync_DeduplicatesByProviderAndProviderId()
    {
        var provider = new FakeProvider([
            new MetadataItem { ProviderName = "Tmdb", ProviderId = "1", MediaType = MediaType.Movie, Name = "A" },
            new MetadataItem { ProviderName = "Tmdb", ProviderId = "1", MediaType = MediaType.Movie, Name = "A duplicate" },
            new MetadataItem { ProviderName = "Tmdb", ProviderId = "2", MediaType = MediaType.Movie, Name = "B" }
        ]);
        var aggregator = new MetadataAggregator([provider], NullLogger<MetadataAggregator>.Instance);

        var results = await aggregator.SearchAsync(new MetadataSearchRequest { MediaType = MediaType.Movie, Query = "A" }, CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.Contains(results, r => r.ProviderId == "1" && r.Name == "A");
        Assert.Contains(results, r => r.ProviderId == "2");
    }

    private sealed class FakeProvider(IReadOnlyList<MetadataItem> items) : IMetadataSourceProvider
    {
        public string Name => "Tmdb";

        public bool IsEnabled => true;

        public bool Supports(MediaType type) => type == MediaType.Movie;

        public Task<IReadOnlyList<MetadataItem>> SearchAsync(MetadataSearchRequest request, CancellationToken cancellationToken)
            => Task.FromResult(items);

        public Task<MetadataItem?> GetByProviderIdAsync(MediaType type, string providerId, string language, CancellationToken cancellationToken)
            => Task.FromResult(items.FirstOrDefault(i => i.ProviderId == providerId));

        public Task<MetadataItem?> FindByExternalIdAsync(string externalId, string externalSource, string language, CancellationToken cancellationToken)
            => Task.FromResult<MetadataItem?>(null);
    }
}
