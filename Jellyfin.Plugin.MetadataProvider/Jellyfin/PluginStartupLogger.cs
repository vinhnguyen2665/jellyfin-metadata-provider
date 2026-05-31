using Jellyfin.Plugin.MetadataProvider.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.MetadataProvider.Jellyfin;

public sealed class PluginStartupLogger : IHostedService
{
    private readonly ILogger<PluginStartupLogger> _logger;

    public PluginStartupLogger(ILogger<PluginStartupLogger> logger)
    {
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var config = Plugin.Instance?.Configuration ?? new PluginConfiguration();
        _logger.LogInformation("Plugin loaded name=MetadataProvider enabled={Enabled} language={Language} country={Country}", config.IsEnabled, config.Language, config.Country);
        _logger.LogInformation("TMDB config {ConfigState}", config.IsTmdbValid() ? "valid" : "invalid");
        _logger.LogInformation("OMDb config {ConfigState}", config.IsOmdbValid() ? "valid" : "invalid");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
        => Task.CompletedTask;
}
