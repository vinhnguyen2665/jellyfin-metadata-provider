using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.MetadataProvider.DTOs.Omdb;

public sealed class OmdbSearchResponse
{
    [JsonPropertyName("Search")]
    public List<OmdbSearchResult> Search { get; init; } = [];

    [JsonPropertyName("Response")]
    public string? Response { get; init; }

    [JsonPropertyName("Error")]
    public string? Error { get; init; }
}

public sealed class OmdbSearchResult
{
    [JsonPropertyName("Title")]
    public string? Title { get; init; }

    [JsonPropertyName("Year")]
    public string? Year { get; init; }

    [JsonPropertyName("imdbID")]
    public string? ImdbId { get; init; }

    [JsonPropertyName("Type")]
    public string? Type { get; init; }

    [JsonPropertyName("Poster")]
    public string? Poster { get; init; }
}

public sealed class OmdbItemResponse
{
    [JsonPropertyName("Title")]
    public string? Title { get; init; }

    [JsonPropertyName("Year")]
    public string? Year { get; init; }

    [JsonPropertyName("Rated")]
    public string? Rated { get; init; }

    [JsonPropertyName("Released")]
    public string? Released { get; init; }

    [JsonPropertyName("Genre")]
    public string? Genre { get; init; }

    [JsonPropertyName("Director")]
    public string? Director { get; init; }

    [JsonPropertyName("Writer")]
    public string? Writer { get; init; }

    [JsonPropertyName("Actors")]
    public string? Actors { get; init; }

    [JsonPropertyName("Plot")]
    public string? Plot { get; init; }

    [JsonPropertyName("Poster")]
    public string? Poster { get; init; }

    [JsonPropertyName("imdbRating")]
    public string? ImdbRating { get; init; }

    [JsonPropertyName("imdbID")]
    public string? ImdbId { get; init; }

    [JsonPropertyName("Type")]
    public string? Type { get; init; }

    [JsonPropertyName("Response")]
    public string? Response { get; init; }

    [JsonPropertyName("Error")]
    public string? Error { get; init; }
}
