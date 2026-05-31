# Jellyfin MetadataProvider

`MetadataProvider` is a Jellyfin metadata plugin with a provider-oriented architecture. Jellyfin-facing providers call `MetadataAggregator`; TMDB and OMDb are `IMetadataSourceProvider` implementations behind that boundary.

Sources:

- TMDB: https://www.themoviedb.org/
- OMDb: https://www.omdbapi.com/

## Status

Implemented:

- Movie provider: `IRemoteMetadataProvider<Movie, MovieInfo>`
- Series provider: `IRemoteMetadataProvider<Series, SeriesInfo>`
- BoxSet / Collection provider: `IRemoteMetadataProvider<BoxSet, BoxSetInfo>`
- TMDB API v3 search/detail/find endpoints for movie, TV and collection
- OMDb API search/detail by IMDb id for movie, series and episode at the source-provider layer
- Config class and embedded config page
- `IHttpClientFactory`, logging, `IMemoryCache`, retry for 429/5xx
- Unit tests for TMDB/OMDb mapping, aggregator dedupe, image URL and release date parsing

Season and episode Jellyfin adapters are intentionally left as the next extension point. TMDB supports `/tv/{series_id}/season/{season_number}` and `/tv/{series_id}/season/{season_number}/episode/{episode_number}`; OMDb supports episode lookups by IMDb id. Wiring those into Jellyfin requires reliable parent series id propagation from Jellyfin lookup info.

## Build

Requires .NET SDK 8 or newer. The plugin targets `net8.0`.

```bash
dotnet restore Jellyfin.Plugin.MetadataProvider/Jellyfin.Plugin.MetadataProvider.csproj
dotnet restore tests/Jellyfin.Plugin.MetadataProvider.Tests/Jellyfin.Plugin.MetadataProvider.Tests.csproj
dotnet format MetadataProvider.sln --no-restore
dotnet build Jellyfin.Plugin.MetadataProvider/Jellyfin.Plugin.MetadataProvider.csproj -c Debug
dotnet build tests/Jellyfin.Plugin.MetadataProvider.Tests/Jellyfin.Plugin.MetadataProvider.Tests.csproj -c Debug
dotnet test tests/Jellyfin.Plugin.MetadataProvider.Tests/Jellyfin.Plugin.MetadataProvider.Tests.csproj -c Debug
```

Or:

```bash
chmod +x scripts/build.sh
./scripts/build.sh Debug
```

The script skips `dotnet format` and `dotnet test` by default because some restricted shells block the named pipe/socket APIs used by Roslyn and VSTest. To run both checks in a normal terminal:

```bash
RUN_FORMAT=true RUN_TESTS=true ./scripts/build.sh Debug
```

On a machine that has only a newer runtime installed, the script defaults `DOTNET_ROLL_FORWARD=Major` for tests. Override it if your local runtime setup does not need roll-forward.

## Install Into Jellyfin

Build the plugin:

```bash
dotnet build Jellyfin.Plugin.MetadataProvider/Jellyfin.Plugin.MetadataProvider.csproj -c Debug
```

Create the plugin folder and copy the DLL:

```bash
mkdir -p /config/plugins/MetadataProvider/
cp Jellyfin.Plugin.MetadataProvider/bin/Debug/net8.0/Jellyfin.Plugin.MetadataProvider.dll /config/plugins/MetadataProvider/
```

For a host Linux install, use:

```bash
sudo mkdir -p /var/lib/jellyfin/plugins/MetadataProvider/
sudo cp Jellyfin.Plugin.MetadataProvider/bin/Debug/net8.0/Jellyfin.Plugin.MetadataProvider.dll /var/lib/jellyfin/plugins/MetadataProvider/
sudo chown -R jellyfin:jellyfin /var/lib/jellyfin/plugins/MetadataProvider/
```

The `chown` step matters: Jellyfin writes `meta.json` and plugin state files inside the plugin folder at startup. If the folder is owned by `root`, startup can fail with `UnauthorizedAccessException: Access to the path '/var/lib/jellyfin/plugins/MetadataProvider/meta.json' is denied`.

Restart Jellyfin after copying:

```bash
sudo systemctl restart jellyfin
```

## Configure Providers

In Jellyfin:

1. Dashboard -> Plugins -> MetadataProvider
2. Enable the provider
3. Paste the TMDB API v4 Bearer Token
4. Paste the OMDb API key
5. Set language, default `vi-VN`
6. Set country, default `VN`
7. Save

TMDB uses `Authorization: Bearer`. OMDb uses the `apikey` query parameter. Neither secret is logged.

## Debug With Docker

Run Jellyfin:

```bash
docker run --rm -it \
  -p 8096:8096 \
  -v jellyfin-config:/config \
  -v jellyfin-cache:/cache \
  -v /path/to/media:/media \
  jellyfin/jellyfin:latest
```

Build and copy:

```bash
dotnet restore Jellyfin.Plugin.MetadataProvider/Jellyfin.Plugin.MetadataProvider.csproj
dotnet build Jellyfin.Plugin.MetadataProvider/Jellyfin.Plugin.MetadataProvider.csproj -c Debug
mkdir -p /path/to/config/plugins/MetadataProvider/
cp Jellyfin.Plugin.MetadataProvider/bin/Debug/net8.0/Jellyfin.Plugin.MetadataProvider.dll /path/to/config/plugins/MetadataProvider/
```

If the Docker container runs as a non-root user, make sure the copied files are writable by that container user. For a Linux bind mount, this usually means running `chown` on the host path that backs `/config/plugins/MetadataProvider/`.

Restart Jellyfin, then check logs:

```bash
docker logs -f <container_name>
```

On Linux service installs:

```bash
journalctl -u jellyfin -f
```

Expected logs include plugin/provider search queries, TMDB/OMDb config validity, upstream response status, mapping results, metadata not found, retryable API errors and exception stack traces.

## Enable Provider In Libraries

In Jellyfin:

1. Dashboard -> Plugins: verify `MetadataProvider` is loaded.
2. Dashboard -> Libraries -> choose Movie or Shows library -> Manage Library.
3. Enable metadata provider `MetadataProvider`.
4. Refresh metadata for a test item.

## Architecture

Main folders:

- `Core/`: `IMetadataSourceProvider`, `MetadataAggregator`
- `Providers/Tmdb/`: TMDB HTTP client, mapping, utilities
- `Providers/Omdb/`: OMDb HTTP client and mapping
- `Jellyfin/`: Jellyfin provider adapters
- `Configuration/`: plugin configuration and config page
- `Models/`: provider-neutral domain model
- `DTOs/`: TMDB and OMDb API DTOs

The extension point for new sources is:

```csharp
public sealed class ImdbProvider : IMetadataSourceProvider
{
    public string Name => "Imdb";
    public bool IsEnabled => true;
    public bool Supports(MediaType type) => type is MediaType.Movie or MediaType.Series;

    public Task<IReadOnlyList<MetadataItem>> SearchAsync(
        MetadataSearchRequest request,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<MetadataItem?> GetByProviderIdAsync(
        MediaType type,
        string providerId,
        string language,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public Task<MetadataItem?> FindByExternalIdAsync(
        string externalId,
        string externalSource,
        string language,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
```

Register it in `PluginServiceRegistrator`:

```csharp
serviceCollection.AddSingleton<ImdbProvider>();
serviceCollection.AddSingleton<IMetadataSourceProvider>(sp => sp.GetRequiredService<ImdbProvider>());
```

`MetadataAggregator` will include it automatically when enabled and supported.
