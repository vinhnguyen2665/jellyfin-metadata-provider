using System.Text.Json.Serialization;

namespace Jellyfin.Plugin.MetadataProvider.DTOs.Tmdb;

public sealed class TmdbPagedResponse<T>
{
    [JsonPropertyName("results")]
    public List<T> Results { get; init; } = [];
}

public sealed class TmdbMovieSearchResult
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("original_title")]
    public string? OriginalTitle { get; init; }

    [JsonPropertyName("overview")]
    public string? Overview { get; init; }

    [JsonPropertyName("release_date")]
    public string? ReleaseDate { get; init; }

    [JsonPropertyName("poster_path")]
    public string? PosterPath { get; init; }

    [JsonPropertyName("vote_average")]
    public double? VoteAverage { get; init; }
}

public sealed class TmdbTvSearchResult
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("original_name")]
    public string? OriginalName { get; init; }

    [JsonPropertyName("overview")]
    public string? Overview { get; init; }

    [JsonPropertyName("first_air_date")]
    public string? FirstAirDate { get; init; }

    [JsonPropertyName("poster_path")]
    public string? PosterPath { get; init; }

    [JsonPropertyName("vote_average")]
    public double? VoteAverage { get; init; }
}

public sealed class TmdbCollectionSearchResult
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("overview")]
    public string? Overview { get; init; }

    [JsonPropertyName("poster_path")]
    public string? PosterPath { get; init; }
}

public sealed class TmdbMovieDetail
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("original_title")]
    public string? OriginalTitle { get; init; }

    [JsonPropertyName("overview")]
    public string? Overview { get; init; }

    [JsonPropertyName("release_date")]
    public string? ReleaseDate { get; init; }

    [JsonPropertyName("poster_path")]
    public string? PosterPath { get; init; }

    [JsonPropertyName("backdrop_path")]
    public string? BackdropPath { get; init; }

    [JsonPropertyName("vote_average")]
    public double? VoteAverage { get; init; }

    [JsonPropertyName("imdb_id")]
    public string? ImdbId { get; init; }

    [JsonPropertyName("genres")]
    public List<TmdbGenre> Genres { get; init; } = [];

    [JsonPropertyName("credits")]
    public TmdbCredits? Credits { get; init; }

    [JsonPropertyName("release_dates")]
    public TmdbReleaseDatesResponse? ReleaseDates { get; init; }
}

public sealed class TmdbTvDetail
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("original_name")]
    public string? OriginalName { get; init; }

    [JsonPropertyName("overview")]
    public string? Overview { get; init; }

    [JsonPropertyName("first_air_date")]
    public string? FirstAirDate { get; init; }

    [JsonPropertyName("poster_path")]
    public string? PosterPath { get; init; }

    [JsonPropertyName("backdrop_path")]
    public string? BackdropPath { get; init; }

    [JsonPropertyName("vote_average")]
    public double? VoteAverage { get; init; }

    [JsonPropertyName("genres")]
    public List<TmdbGenre> Genres { get; init; } = [];

    [JsonPropertyName("credits")]
    public TmdbCredits? Credits { get; init; }

    [JsonPropertyName("external_ids")]
    public TmdbExternalIds? ExternalIds { get; init; }

    [JsonPropertyName("content_ratings")]
    public TmdbContentRatingsResponse? ContentRatings { get; init; }
}

public sealed class TmdbSeasonDetail
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("overview")]
    public string? Overview { get; init; }

    [JsonPropertyName("air_date")]
    public string? AirDate { get; init; }

    [JsonPropertyName("poster_path")]
    public string? PosterPath { get; init; }

    [JsonPropertyName("season_number")]
    public int SeasonNumber { get; init; }

    [JsonPropertyName("episodes")]
    public List<TmdbEpisodeDetail> Episodes { get; init; } = [];
}

public sealed class TmdbEpisodeDetail
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("overview")]
    public string? Overview { get; init; }

    [JsonPropertyName("air_date")]
    public string? AirDate { get; init; }

    [JsonPropertyName("still_path")]
    public string? StillPath { get; init; }

    [JsonPropertyName("episode_number")]
    public int EpisodeNumber { get; init; }

    [JsonPropertyName("season_number")]
    public int SeasonNumber { get; init; }

    [JsonPropertyName("vote_average")]
    public double? VoteAverage { get; init; }
}

public sealed class TmdbCollectionDetail
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("overview")]
    public string? Overview { get; init; }

    [JsonPropertyName("poster_path")]
    public string? PosterPath { get; init; }

    [JsonPropertyName("backdrop_path")]
    public string? BackdropPath { get; init; }
}

public sealed class TmdbGenre
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }
}

public sealed class TmdbCredits
{
    [JsonPropertyName("cast")]
    public List<TmdbCastMember> Cast { get; init; } = [];

    [JsonPropertyName("crew")]
    public List<TmdbCrewMember> Crew { get; init; } = [];
}

public sealed class TmdbCastMember
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("character")]
    public string? Character { get; init; }

    [JsonPropertyName("order")]
    public int? Order { get; init; }

    [JsonPropertyName("profile_path")]
    public string? ProfilePath { get; init; }
}

public sealed class TmdbCrewMember
{
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("job")]
    public string? Job { get; init; }

    [JsonPropertyName("profile_path")]
    public string? ProfilePath { get; init; }
}

public sealed class TmdbExternalIds
{
    [JsonPropertyName("imdb_id")]
    public string? ImdbId { get; init; }

    [JsonPropertyName("tvdb_id")]
    public int? TvdbId { get; init; }
}

public sealed class TmdbContentRatingsResponse
{
    [JsonPropertyName("results")]
    public List<TmdbContentRating> Results { get; init; } = [];
}

public sealed class TmdbContentRating
{
    [JsonPropertyName("iso_3166_1")]
    public string? Country { get; init; }

    [JsonPropertyName("rating")]
    public string? Rating { get; init; }
}

public sealed class TmdbReleaseDatesResponse
{
    [JsonPropertyName("results")]
    public List<TmdbReleaseDateCountry> Results { get; init; } = [];
}

public sealed class TmdbReleaseDateCountry
{
    [JsonPropertyName("iso_3166_1")]
    public string? Country { get; init; }

    [JsonPropertyName("release_dates")]
    public List<TmdbReleaseDateCertification> ReleaseDates { get; init; } = [];
}

public sealed class TmdbReleaseDateCertification
{
    [JsonPropertyName("certification")]
    public string? Certification { get; init; }
}

public sealed class TmdbFindResponse
{
    [JsonPropertyName("movie_results")]
    public List<TmdbMovieSearchResult> MovieResults { get; init; } = [];

    [JsonPropertyName("tv_results")]
    public List<TmdbTvSearchResult> TvResults { get; init; } = [];
}
