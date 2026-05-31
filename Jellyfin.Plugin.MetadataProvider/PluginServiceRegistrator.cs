using Jellyfin.Plugin.MetadataProvider.Core;
using Jellyfin.Plugin.MetadataProvider.Jellyfin;
using Jellyfin.Plugin.MetadataProvider.Providers.Omdb;
using Jellyfin.Plugin.MetadataProvider.Providers.Tmdb;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Plugins;
using MediaBrowser.Controller.Providers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Jellyfin.Plugin.MetadataProvider;

public sealed class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddMemoryCache();
        serviceCollection.AddHttpClient(TmdbConstants.HttpClientName, client =>
        {
            client.BaseAddress = new Uri(TmdbConstants.ApiBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Jellyfin.Plugin.MetadataProvider/0.1");
        });
        serviceCollection.AddHttpClient(OmdbConstants.HttpClientName, client =>
        {
            client.BaseAddress = new Uri(OmdbConstants.ApiBaseUrl);
            client.Timeout = TimeSpan.FromSeconds(20);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Jellyfin.Plugin.MetadataProvider/0.1");
        });

        serviceCollection.AddSingleton<TmdbClient>();
        serviceCollection.AddSingleton<TmdbMetadataSourceProvider>();
        serviceCollection.AddSingleton<IMetadataSourceProvider>(sp => sp.GetRequiredService<TmdbMetadataSourceProvider>());
        serviceCollection.AddSingleton<OmdbClient>();
        serviceCollection.AddSingleton<OmdbMetadataSourceProvider>();
        serviceCollection.AddSingleton<IMetadataSourceProvider>(sp => sp.GetRequiredService<OmdbMetadataSourceProvider>());
        serviceCollection.AddSingleton<MetadataAggregator>();
        serviceCollection.AddHostedService<PluginStartupLogger>();

        serviceCollection.AddSingleton<MultiMovieProvider>();
        serviceCollection.AddSingleton<IRemoteMetadataProvider<Movie, MovieInfo>>(sp => sp.GetRequiredService<MultiMovieProvider>());
        serviceCollection.AddSingleton<IRemoteSearchProvider<MovieInfo>>(sp => sp.GetRequiredService<MultiMovieProvider>());

        serviceCollection.AddSingleton<MultiSeriesProvider>();
        serviceCollection.AddSingleton<IRemoteMetadataProvider<Series, SeriesInfo>>(sp => sp.GetRequiredService<MultiSeriesProvider>());
        serviceCollection.AddSingleton<IRemoteSearchProvider<SeriesInfo>>(sp => sp.GetRequiredService<MultiSeriesProvider>());

        serviceCollection.AddSingleton<MultiSeasonProvider>();
        serviceCollection.AddSingleton<IRemoteMetadataProvider<Season, SeasonInfo>>(sp => sp.GetRequiredService<MultiSeasonProvider>());

        serviceCollection.AddSingleton<MultiEpisodeProvider>();
        serviceCollection.AddSingleton<IRemoteMetadataProvider<Episode, EpisodeInfo>>(sp => sp.GetRequiredService<MultiEpisodeProvider>());

        serviceCollection.AddSingleton<MultiBoxSetProvider>();
        serviceCollection.AddSingleton<IRemoteMetadataProvider<BoxSet, BoxSetInfo>>(sp => sp.GetRequiredService<MultiBoxSetProvider>());
        serviceCollection.AddSingleton<IRemoteSearchProvider<BoxSetInfo>>(sp => sp.GetRequiredService<MultiBoxSetProvider>());
    }
}
