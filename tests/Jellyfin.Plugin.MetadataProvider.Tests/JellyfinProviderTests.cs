using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Jellyfin;
using Jellyfin.Plugin.MetadataProvider.Models;
using MediaBrowser.Controller.Providers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using JellyfinProviderId = MediaBrowser.Model.Entities.MetadataProvider;

namespace Jellyfin.Plugin.MetadataProvider.Tests;

public sealed class JellyfinProviderTests
{
    [Fact]
    public async Task SeasonProvider_UsesSeriesTmdbIdAndSeasonNumber()
    {
        var source = new FakeProvider(new MetadataItem
        {
            ProviderName = "Tmdb",
            ProviderId = "217553/1",
            MediaType = MediaType.Season,
            Name = "Season 1",
            SeasonNumber = 1,
            ProviderIds = new MetadataProviderIds { Tmdb = "217553" }
        });
        var provider = new MultiSeasonProvider(
            new MetadataAggregator([source], NullLogger<MetadataAggregator>.Instance),
            new FakeHttpClientFactory(),
            NullLogger<MultiSeasonProvider>.Instance);

        var result = await provider.GetMetadata(new SeasonInfo
        {
            IndexNumber = 1,
            MetadataLanguage = "vi-VN",
            SeriesProviderIds = new Dictionary<string, string>
            {
                [JellyfinProviderId.Tmdb.ToString()] = "217553"
            }
        }, CancellationToken.None);

        Assert.True(result.HasMetadata);
        Assert.NotNull(result.Item);
        Assert.Equal("Season 1", result.Item.Name);
        Assert.Equal(1, result.Item.IndexNumber);
        Assert.Equal(MediaType.Season, source.LastMediaType);
        Assert.Equal("217553/1", source.LastProviderId);
        Assert.Equal("vi-VN", source.LastLanguage);
    }

    [Fact]
    public async Task EpisodeProvider_UsesSeriesTmdbIdAndEpisodeNumbers()
    {
        var source = new FakeProvider(new MetadataItem
        {
            ProviderName = "Tmdb",
            ProviderId = "217553/1/2",
            MediaType = MediaType.Episode,
            Name = "Episode 2",
            SeasonNumber = 1,
            EpisodeNumber = 2,
            ProviderIds = new MetadataProviderIds { Tmdb = "217553" }
        });
        var provider = new MultiEpisodeProvider(
            new MetadataAggregator([source], NullLogger<MetadataAggregator>.Instance),
            new FakeHttpClientFactory(),
            NullLogger<MultiEpisodeProvider>.Instance);

        var result = await provider.GetMetadata(new EpisodeInfo
        {
            ParentIndexNumber = 1,
            IndexNumber = 2,
            MetadataLanguage = "vi-VN",
            SeriesProviderIds = new Dictionary<string, string>
            {
                [JellyfinProviderId.Tmdb.ToString()] = "217553"
            }
        }, CancellationToken.None);

        Assert.True(result.HasMetadata);
        Assert.NotNull(result.Item);
        Assert.Equal("Episode 2", result.Item.Name);
        Assert.Equal(1, result.Item.ParentIndexNumber);
        Assert.Equal(2, result.Item.IndexNumber);
        Assert.Equal(MediaType.Episode, source.LastMediaType);
        Assert.Equal("217553/1/2", source.LastProviderId);
        Assert.Equal("vi-VN", source.LastLanguage);
    }

    private sealed class FakeProvider(MetadataItem item) : IMetadataSourceProvider
    {
        public MediaType? LastMediaType { get; private set; }

        public string? LastProviderId { get; private set; }

        public string? LastLanguage { get; private set; }

        public string Name => "Tmdb";

        public bool IsEnabled => true;

        public bool Supports(MediaType type) => type is MediaType.Season or MediaType.Episode;

        public Task<IReadOnlyList<MetadataItem>> SearchAsync(MetadataSearchRequest request, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<MetadataItem>>([]);

        public Task<MetadataItem?> GetByProviderIdAsync(MediaType type, string providerId, string language, CancellationToken cancellationToken)
        {
            LastMediaType = type;
            LastProviderId = providerId;
            LastLanguage = language;

            return Task.FromResult(providerId == item.ProviderId ? item : null);
        }

        public Task<MetadataItem?> FindByExternalIdAsync(string externalId, string externalSource, string language, CancellationToken cancellationToken)
            => Task.FromResult<MetadataItem?>(null);
    }

    private sealed class FakeHttpClientFactory : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new();
    }
}
