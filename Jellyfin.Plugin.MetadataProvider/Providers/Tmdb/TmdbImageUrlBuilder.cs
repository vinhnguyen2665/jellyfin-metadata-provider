namespace Jellyfin.Plugin.MetadataProvider.Providers.Tmdb;

public static class TmdbImageUrlBuilder
{
    public static string? BuildImageUrl(string? path, string size = "original")
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        var cleanPath = path.StartsWith('/') ? path[1..] : path;
        return $"{TmdbConstants.ImageBaseUrl}{size}/{cleanPath}";
    }
}
