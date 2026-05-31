using Jellyfin.Plugin.MetadataProvider.DTOs.Tmdb;
using Jellyfin.Plugin.MetadataProvider.Providers.Tmdb;
using Xunit;

namespace Jellyfin.Plugin.MetadataProvider.Tests;

public sealed class TmdbMapperTests
{
    [Fact]
    public void MovieDetailMapping_CopiesCoreFieldsAndProviderIds()
    {
        var item = TmdbMapper.FromMovieDetail(new TmdbMovieDetail
        {
            Id = 680,
            Title = "Pulp Fiction",
            OriginalTitle = "Pulp Fiction",
            Overview = "A test overview",
            ReleaseDate = "1994-09-10",
            VoteAverage = 8.5,
            ImdbId = "tt0110912",
            PosterPath = "/poster.jpg",
            BackdropPath = "/backdrop.jpg",
            Genres = [new TmdbGenre { Name = "Crime" }],
            Credits = new TmdbCredits
            {
                Cast = [new TmdbCastMember { Name = "John Travolta", Character = "Vincent Vega", Order = 0 }],
                Crew = [new TmdbCrewMember { Name = "Quentin Tarantino", Job = "Director" }]
            },
            ReleaseDates = new TmdbReleaseDatesResponse
            {
                Results =
                [
                    new TmdbReleaseDateCountry
                    {
                        Country = "US",
                        ReleaseDates = [new TmdbReleaseDateCertification { Certification = "R" }]
                    }
                ]
            }
        }, "US");

        Assert.Equal("680", item.ProviderId);
        Assert.Equal("tt0110912", item.ProviderIds.Imdb);
        Assert.Equal(1994, item.ProductionYear);
        Assert.Equal("R", item.OfficialRating);
        Assert.Contains(item.Genres, g => g.Name == "Crime");
        Assert.Contains(item.People, p => p.Name == "Quentin Tarantino" && p.Type == "Director");
        Assert.Contains(item.Images, i => i.Type == "Primary" && i.Url.EndsWith("/poster.jpg", StringComparison.Ordinal));
    }
}
