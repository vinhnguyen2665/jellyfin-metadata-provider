using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.MetadataProvider.Configuration;

public sealed class PluginConfiguration : BasePluginConfiguration
{
    public PluginConfiguration()
    {
        IsEnabled = true;
        TmdbBearerToken = string.Empty;
        OmdbApiKey = string.Empty;
        Language = "vi-VN";
        Country = "VN";
        ProviderOrder = ["Tmdb", "Omdb"];
        HttpTimeoutSeconds = 20;
        CacheMinutes = 60;
    }

    public bool IsEnabled { get; set; }

    public string TmdbBearerToken { get; set; }

    public string OmdbApiKey { get; set; }

    public string Language { get; set; }

    public string Country { get; set; }

    public string[] ProviderOrder { get; set; }

    public int HttpTimeoutSeconds { get; set; }

    public int CacheMinutes { get; set; }

    public bool IsTmdbValid() => IsEnabled && !string.IsNullOrWhiteSpace(TmdbBearerToken);

    public bool IsOmdbValid() => IsEnabled && !string.IsNullOrWhiteSpace(OmdbApiKey);
}
