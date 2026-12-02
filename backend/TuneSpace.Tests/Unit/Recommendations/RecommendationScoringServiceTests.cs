using TuneSpace.Application.Services.MusicDiscovery;
using TuneSpace.Core.Common;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;
using Xunit;

namespace TuneSpace.Tests.Unit.Recommendations;

public class RecommendationScoringServiceTests
{
    private readonly IRecommendationScoringService _scoring = new RecommendationScoringService();

    private static TasteProfile Profile(double adventurousness = 0.5)
    {
        var profile = new TasteProfile
        {
            UserId = Guid.NewGuid(),
            Location = ParsedLocation.Parse("Sofia, Bulgaria"),
            Adventurousness = adventurousness
        };
        profile.AddGenre("post-rock", 1.0);
        profile.AddGenre("shoegaze", 0.6);
        profile.Normalize();
        return profile;
    }

    [Fact]
    public void Score_ShouldRankALocalMatchingTuneSpaceBandAboveAMainstreamStranger()
    {
        var local = new BandModel { Name = "Local Band", Genres = ["post-rock"], Location = "Sofia, Bulgaria", IsRegistered = true };
        var mainstream = new BandModel { Name = "Big Band", Genres = ["pop"], Location = "Los Angeles, United States", Listeners = 2_000_000 };

        _scoring.Score([local, mainstream], Profile(), null, new Dictionary<string, DateTime>());

        Assert.True(local.RelevanceScore > mainstream.RelevanceScore);
        Assert.InRange(local.RelevanceScore, 0, 1);
        Assert.Equal(1.0, local.ScoringFactors[RecommendationFactors.LocationMatch]);
        Assert.Equal(1.0, local.ScoringFactors[RecommendationFactors.RegisteredBand]);
    }

    [Fact]
    public void Score_ShouldDampRecentlyRecommendedArtists()
    {
        var fresh = new BandModel { Name = "Fresh", Genres = ["post-rock"], SimilarityMatch = 0.8 };
        var repeated = new BandModel { Name = "Repeated", Genres = ["post-rock"], SimilarityMatch = 0.8 };
        var recent = new Dictionary<string, DateTime> { ["repeated"] = DateTime.UtcNow };

        _scoring.Score([fresh, repeated], Profile(), null, recent);

        Assert.True(fresh.RelevanceScore > repeated.RelevanceScore);
    }

    [Fact]
    public void Score_ShouldUseLearnedWeights()
    {
        var similar = new BandModel { Name = "Similar", SimilarityMatch = 1.0 };
        var learned = new Dictionary<string, double> { [RecommendationFactors.SimilarArtist] = RecommendationFactors.MaxWeight };

        _scoring.Score([similar], Profile(), null, new Dictionary<string, DateTime>());
        var withDefaults = similar.RelevanceScore;

        _scoring.Score([similar], Profile(), learned, new Dictionary<string, DateTime>());

        Assert.True(similar.RelevanceScore > withDefaults);
    }

    [Fact]
    public void Score_ShouldNotBoostRegisteredBandsThatDoNotFit()
    {
        var unrelated = new BandModel { Name = "Unrelated", Genres = ["polka"], Location = "Oslo, Norway", IsRegistered = true };
        var weakFit = new BandModel { Name = "Weak fit", Genres = ["shoegaze"], Location = "Oslo, Norway", IsRegistered = true };
        var strongMatch = new BandModel { Name = "Strong match", Genres = ["post-rock", "shoegaze"], SimilarityMatch = 0.9, Listeners = 8_000 };

        _scoring.Score([unrelated, weakFit, strongMatch], Profile(), null, new Dictionary<string, DateTime>());

        Assert.Equal(0.0, unrelated.ScoringFactors[RecommendationFactors.RegisteredBand]);
        Assert.Equal(0.6, weakFit.ScoringFactors[RecommendationFactors.RegisteredBand], 3);
        Assert.True(strongMatch.RelevanceScore > weakFit.RelevanceScore);
        Assert.True(weakFit.RelevanceScore > unrelated.RelevanceScore);
    }

    [Fact]
    public void Score_ShouldKeepARecentlyShownStrongMatchAboveWeakOnes()
    {
        var strong = new BandModel { Name = "Strong", Genres = ["post-rock"], Location = "Sofia, Bulgaria", IsRegistered = true };
        var weak = new BandModel { Name = "Weak", Genres = ["shoegaze"], Location = "Plovdiv, Bulgaria", IsRegistered = true };
        var recent = new Dictionary<string, DateTime> { ["strong"] = DateTime.UtcNow };

        _scoring.Score([strong, weak], Profile(adventurousness: 0), null, recent);

        Assert.True(strong.RelevanceScore > weak.RelevanceScore);
    }

    [Fact]
    public void BuildWeights_ShouldFavourObscurityForAdventurousUsers()
    {
        var cautious = RecommendationScoringService.BuildWeights(null, 0.0, includeAI: false);
        var adventurous = RecommendationScoringService.BuildWeights(null, 1.0, includeAI: false);

        Assert.True(adventurous[RecommendationFactors.Obscurity] > cautious[RecommendationFactors.Obscurity]);
        Assert.True(adventurous[RecommendationFactors.GenreMatch] < cautious[RecommendationFactors.GenreMatch]);
        Assert.False(adventurous.ContainsKey(RecommendationFactors.AIConfidence));
    }

    [Theory]
    [InlineData(0, false, 0.7)]
    [InlineData(1_000, false, 0.5)]
    [InlineData(1_000_000, false, 0.0)]
    [InlineData(0, true, 1.0)]
    public void Obscurity_ShouldFallWithListeners(int listeners, bool registered, double expected)
    {
        var band = new BandModel { Listeners = listeners, IsRegistered = registered };

        Assert.Equal(expected, RecommendationScoringService.Obscurity(band), 3);
    }

    [Fact]
    public void GenreMatch_ShouldUseProfileWeights()
    {
        var weights = new Dictionary<string, double> { ["post-rock"] = 1.0, ["shoegaze"] = 0.5 };

        Assert.Equal(1.0, RecommendationScoringService.GenreMatch(["Post Rock"], weights));
        Assert.Equal(0.5, RecommendationScoringService.GenreMatch(["shoegaze"], weights));
        Assert.Equal(0.0, RecommendationScoringService.GenreMatch(["polka"], weights));
        Assert.Equal(0.0, RecommendationScoringService.GenreMatch([], weights));
    }

    [Fact]
    public void SelectDiverse_ShouldSpreadRegisteredBandsThroughTheList()
    {
        var external = Enumerable.Range(0, 20)
            .Select(i => new BandModel { Name = $"External {i}", Genres = ["post-rock"], RelevanceScore = 0.9 - (i * 0.01) })
            .ToList();
        var registered = Enumerable.Range(0, 5)
            .Select(i => new BandModel { Name = $"Registered {i}", Genres = ["post-rock"], IsRegistered = true, RelevanceScore = 0.5 })
            .ToList();

        var selected = _scoring.SelectDiverse([.. external, .. registered], 10, 0.3, 0.3);

        Assert.Equal(10, selected.Count);
        Assert.Equal(3, selected.Count(band => band.IsRegistered));
        Assert.Contains(selected.Take(4), band => band.IsRegistered);
    }

    [Fact]
    public void SelectDiverse_ShouldPreferVarietyOverNearDuplicates()
    {
        var candidates = new List<BandModel>
        {
            new() { Name = "A", Genres = ["post-rock"], RelevanceScore = 0.90 },
            new() { Name = "B", Genres = ["post-rock"], RelevanceScore = 0.88 },
            new() { Name = "C", Genres = ["shoegaze"], RelevanceScore = 0.80 },
        };

        var selected = _scoring.SelectDiverse(candidates, 2, 0.5, 0);

        Assert.Equal(["A", "C"], selected.Select(band => band.Name));
    }

    [Fact]
    public void SelectDiverse_ShouldNotForceIrrelevantRegisteredBands()
    {
        var candidates = new List<BandModel>
        {
            new() { Name = "Great", RelevanceScore = 0.9 },
            new() { Name = "Good", RelevanceScore = 0.8 },
            new() { Name = "Weak registered", IsRegistered = true, RelevanceScore = 0.1 },
        };

        var selected = _scoring.SelectDiverse(candidates, 2, 0.3, 0.5);

        Assert.DoesNotContain(selected, band => band.IsRegistered);
    }
}
