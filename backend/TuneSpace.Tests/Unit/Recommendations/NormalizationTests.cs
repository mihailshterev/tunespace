using TuneSpace.Core.Common;
using TuneSpace.Core.Models;
using Xunit;

namespace TuneSpace.Tests.Unit.Recommendations;

public class NormalizationTests
{
    [Theory]
    [InlineData("Sofia, Bulgaria", "Sofia", "BG")]
    [InlineData("Bulgaria, Sofia", "Sofia", "BG")]
    [InlineData("BG", null, "BG")]
    [InlineData("Berlin, Germany", "Berlin", "DE")]
    [InlineData("Manchester, UK", "Manchester", "GB")]
    public void ParsedLocation_ShouldRecognizeCityAndCountryInAnyOrder(string input, string? city, string countryCode)
    {
        var location = ParsedLocation.Parse(input);

        Assert.Equal(city, location.City);
        Assert.Equal(countryCode, location.CountryCode);
    }

    [Theory]
    [InlineData("Sunn O)))", "Sunn O)))")]
    [InlineData("100%", "100\\%")]
    [InlineData("a_b", "a\\_b")]
    [InlineData("back\\slash", "back\\\\slash")]
    public void LikePattern_ShouldEscapeWildcards(string input, string expected)
    {
        Assert.Equal(expected, LikePattern.Escape(input));
    }

    [Fact]
    public void ParsedLocation_ShouldMatchSameCityAcrossFormats()
    {
        var user = ParsedLocation.Parse("Sofia, Bulgaria");

        Assert.Equal(LocationMatch.City, ParsedLocation.Parse("Bulgaria, Sofia").MatchAgainst(user));
        Assert.Equal(LocationMatch.Country, ParsedLocation.Parse("Plovdiv, BG").MatchAgainst(user));
        Assert.Equal(LocationMatch.Country, ParsedLocation.Parse("Bulgaria").MatchAgainst(user));
        Assert.Equal(LocationMatch.None, ParsedLocation.Parse("Sofia, Germany").MatchAgainst(user));
        Assert.Equal(LocationMatch.None, ParsedLocation.Empty.MatchAgainst(user));
    }

    [Fact]
    public void CountryCatalog_ShouldGiveBandcampGeoNameIdsForKnownCountries()
    {
        Assert.Equal(732800, CountryCatalog.GetGeoNameId("BG"));
        Assert.Equal(2017370, CountryCatalog.GetGeoNameId("RU"));
        Assert.Equal(1835841, CountryCatalog.GetGeoNameId("KR"));
        Assert.Equal(298795, CountryCatalog.GetGeoNameId("TR"));
        Assert.Equal(0, CountryCatalog.GetGeoNameId(null));
        Assert.Equal(0, CountryCatalog.GetGeoNameId("ZZ"));
    }

    [Theory]
    [InlineData("Hip-Hop", "hip hop")]
    [InlineData("hiphop", "hip hop")]
    [InlineData("  Post   Rock ", "post-rock")]
    [InlineData("Indie Rock", "indie rock")]
    [InlineData("seen live", null)]
    [InlineData("80s", null)]
    [InlineData("2010s", null)]
    public void NormalizeGenre_ShouldCanonicalizeAndDropNonGenreTags(string input, string? expected)
    {
        Assert.Equal(expected, MusicTextNormalizer.NormalizeGenre(input));
    }

    [Fact]
    public void GenreSimilarity_ShouldGiveHalfCreditForMoreSpecificGenres()
    {
        Assert.Equal(1.0, MusicTextNormalizer.GenreSimilarity("indie rock", "indie rock"));
        Assert.Equal(0.5, MusicTextNormalizer.GenreSimilarity("rock", "indie rock"));
        Assert.Equal(0.0, MusicTextNormalizer.GenreSimilarity("rock", "rockabilly"));
    }

    [Theory]
    [InlineData("The Cure", "cure")]
    [InlineData("  Sunn   O)))  ", "sunn o)))")]
    [InlineData("Theory of a Deadman", "theory of a deadman")]
    public void NormalizeArtistName_ShouldIgnoreCaseSpacingAndLeadingThe(string input, string expected)
    {
        Assert.Equal(expected, MusicTextNormalizer.NormalizeArtistName(input));
    }
}
