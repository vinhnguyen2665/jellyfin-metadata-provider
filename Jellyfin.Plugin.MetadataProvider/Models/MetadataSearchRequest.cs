namespace Jellyfin.Plugin.MetadataProvider.Models;

public sealed class MetadataSearchRequest
{
    public required MediaType MediaType { get; init; }

    public required string Query { get; init; }

    public int? Year { get; init; }

    public string Language { get; init; } = "vi-VN";

    public string? Country { get; init; }

    public IReadOnlyDictionary<string, string> ProviderIds { get; init; } = new Dictionary<string, string>();
}
