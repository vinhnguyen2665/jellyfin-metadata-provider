using Jellyfin.Plugin.MetadataProvider.DTOs.Omdb;
using Jellyfin.Plugin.MetadataProvider.Models;
using Jellyfin.Plugin.MetadataProvider.Providers.Omdb;
using Xunit;

namespace Jellyfin.Plugin.MetadataProvider.Tests;

public sealed class OmdbMapperTests
{
    [Fact]
    public void DetailMapping_CopiesCoreFieldsAndPeople()
    {
        var item = OmdbMapper.FromDetail(new OmdbItemResponse
        {
            Title = "The Matrix",
            Year = "1999",
            Rated = "R",
            Released = "31 Mar 1999",
            Genre = "Action, Sci-Fi",
            Director = "Lana Wachowski, Lilly Wachowski",
            Writer = "Lana Wachowski",
            Actors = "Keanu Reeves, Laurence Fishburne",
            Plot = "A computer hacker learns about reality.",
            Poster = "https://example.test/poster.jpg",
            ImdbRating = "8.7",
            ImdbId = "tt0133093",
            Type = "movie"
        }, MediaType.Movie);

        Assert.Equal("Omdb", item.ProviderName);
        Assert.Equal("tt0133093", item.ProviderId);
        Assert.Equal(1999, item.ProductionYear);
        Assert.Equal("R", item.OfficialRating);
        Assert.Equal(8.7f, item.CommunityRating);
        Assert.Equal("tt0133093", item.ProviderIds.Imdb);
        Assert.Contains(item.Genres, g => g.Name == "Sci-Fi");
        Assert.Contains(item.People, p => p.Name == "Keanu Reeves" && p.Type == "Actor");
        Assert.Contains(item.People, p => p.Name == "Lana Wachowski" && p.Type == "Director");
    }

    [Theory]
    [InlineData("1999", 1999)]
    [InlineData("2011-2019", 2011)]
    public void ParseYear_UsesFirstYear(string value, int expected)
    {
        Assert.Equal(expected, OmdbMapper.ParseYear(value));
    }
}
