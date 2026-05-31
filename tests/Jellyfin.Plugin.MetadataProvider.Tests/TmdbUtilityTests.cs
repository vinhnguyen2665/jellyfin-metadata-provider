using Jellyfin.Plugin.MetadataProvider.Providers.Tmdb;
using Xunit;

namespace Jellyfin.Plugin.MetadataProvider.Tests;

public sealed class TmdbUtilityTests
{
    [Theory]
    [InlineData("/abc.jpg", "https://image.tmdb.org/t/p/original/abc.jpg")]
    [InlineData("abc.jpg", "https://image.tmdb.org/t/p/original/abc.jpg")]
    public void BuildImageUrl_NormalizesPath(string path, string expected)
    {
        Assert.Equal(expected, TmdbImageUrlBuilder.BuildImageUrl(path));
    }

    [Fact]
    public void ParseDate_ReturnsUtcDate()
    {
        var date = TmdbDateParser.ParseDate("2024-03-19");

        Assert.NotNull(date);
        Assert.Equal(2024, date.Value.Year);
        Assert.Equal(DateTimeKind.Utc, date.Value.Kind);
    }

    [Fact]
    public void ParseDate_ReturnsNullForInvalidInput()
    {
        Assert.Null(TmdbDateParser.ParseDate("2024-03-19 12:02:27 UTC"));
    }
}
