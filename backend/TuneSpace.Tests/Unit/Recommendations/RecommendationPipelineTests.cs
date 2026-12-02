using System.Text.Json;
using TuneSpace.Application.Services;
using TuneSpace.Application.Services.AI;
using TuneSpace.Application.Services.MusicDiscovery;
using TuneSpace.Core.Common;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Models;
using Xunit;

namespace TuneSpace.Tests.Unit.Recommendations;

public class RecommendationPipelineTests
{
    [Fact]
    public void Merge_ShouldCombineSourcesAndPreferTheRegisteredBand()
    {
        var bandId = Guid.NewGuid().ToString();
        var similar = new BandModel { Name = "The Spirit Lab", SimilarityMatch = 0.8, SimilarToArtistName = "Mogwai", Genres = ["post-rock"] };
        similar.AddSource(RecommendationSourceNames.SimilarArtists);
        similar.AddReason("Similar to Mogwai");

        var registered = new BandModel { Id = bandId, Name = "Spirit Lab", IsRegistered = true, Genres = ["ambient"] };
        registered.AddSource(RecommendationSourceNames.TuneSpace);

        var merged = MusicDiscoveryService.Merge([[similar], [registered]]);

        var band = Assert.Single(merged);
        Assert.Equal(bandId, band.Id);
        Assert.True(band.IsRegistered);
        Assert.Equal(0.8, band.SimilarityMatch);
        Assert.Equal("Mogwai", band.SimilarToArtistName);
        Assert.Contains(RecommendationSourceNames.SimilarArtists, band.Sources);
        Assert.Contains(RecommendationSourceNames.TuneSpace, band.Sources);
        Assert.Contains("Similar to Mogwai", band.Reasons);
        Assert.Equal(["ambient", "post-rock"], band.Genres.Order());
    }

    [Fact]
    public void AddFinalReasons_ShouldExplainLocationAndUpcomingShows()
    {
        var profile = new TasteProfile { Location = ParsedLocation.Parse("Sofia, Bulgaria") };
        var band = new BandModel
        {
            Name = "Local",
            Location = "Sofia, Bulgaria",
            IsRegistered = true,
            NextEventDate = new DateTime(2026, 12, 12, 20, 0, 0, DateTimeKind.Utc),
            NextEventLocation = "Sofia, Bulgaria"
        };
        band.AddReason("Fans of X also follow them");

        MusicDiscoveryService.AddFinalReasons([band], profile);

        Assert.Equal(["Fans of X also follow them", "Local to Sofia", "Playing Sofia on 12 Dec"], band.Reasons);
    }

    [Fact]
    public void ParseAIResponse_ShouldKeepOnlyCandidatesAndNewSuggestions()
    {
        var candidates = new List<BandModel> { new() { Name = "The Spirit Lab" }, new() { Name = "Hidden Gem" } };
        using var document = JsonDocument.Parse("""
            {
              "ranking": [
                { "name": "Spirit Lab", "score": 0.9, "reason": "Close to Mogwai" },
                { "name": "Made Up Band", "score": 1.0, "reason": "Not a candidate" },
                { "name": "Hidden Gem", "score": 7, "reason": "Out of range score" }
              ],
              "suggestions": [
                { "name": "hidden gem", "reason": "Already a candidate" },
                { "name": "New Artist", "reason": "Fresh" }
              ]
            }
            """);

        var result = AIRecommendationService.Parse(document.RootElement, candidates, maxSuggestions: 5);

        Assert.Equal(2, result.Rankings.Count);
        Assert.Equal(0.9, result.Rankings["spirit lab"].Score);
        Assert.Equal(1.0, result.Rankings["hidden gem"].Score);
        var suggestion = Assert.Single(result.Suggestions);
        Assert.Equal("New Artist", suggestion.Name);
    }

    [Fact]
    public void BuildPrompt_ShouldDescribeTheListenerAndEveryCandidate()
    {
        var profile = new TasteProfile { Location = ParsedLocation.Parse("Sofia, Bulgaria"), Adventurousness = 0.9 };
        profile.AddSeed("Mogwai", 1, TasteProfile.LastFmSource);
        profile.AddGenre("post-rock", 1);

        var prompt = AIRecommendationService.BuildPrompt(profile, [new BandModel { Name = "Local Band", IsRegistered = true }], 3);

        Assert.Contains("Mogwai", prompt);
        Assert.Contains("post-rock", prompt);
        Assert.Contains("Sofia, Bulgaria", prompt);
        Assert.Contains("Local Band", prompt);
        Assert.Contains("on TuneSpace", prompt);
        Assert.Contains("surprised", prompt);
    }

    [Theory]
    [InlineData("like", FeedbackType.Positive, true)]
    [InlineData("not_interested", FeedbackType.Negative, true)]
    [InlineData("click", FeedbackType.None, false)]
    public void ApplyInteraction_ShouldClassifyInteractions(string type, FeedbackType expectedType, bool expectedExplicit)
    {
        var feedback = new RecommendationFeedback();

        var isExplicit = AdaptiveLearningService.ApplyInteraction(feedback, new RecommendationInteraction("Band", type, 0, []));

        Assert.Equal(expectedExplicit, isExplicit);
        Assert.Equal(expectedType, feedback.FeedbackType);
    }

    [Fact]
    public void CalculateSuccess_ShouldRewardFollowsAndPunishDislikes()
    {
        Assert.True(AdaptiveLearningService.CalculateSuccess(new RecommendationFeedback { FollowedBand = true }) > 0);
        Assert.Equal(0, AdaptiveLearningService.CalculateSuccess(new RecommendationFeedback { FeedbackType = FeedbackType.Negative, Clicked = true }));
        Assert.True(AdaptiveLearningService.CalculateSuccess(new RecommendationFeedback { FeedbackType = FeedbackType.Positive }) > 0.5);
    }

    [Fact]
    public void UpdateWeights_ShouldMoveTheFactorsBehindALikeUpAndADislikeDown()
    {
        var factors = new Dictionary<string, double>
        {
            [RecommendationFactors.LocationMatch] = 1.0,
            [RecommendationFactors.Obscurity] = 1.0,
            [RecommendationFactors.GenreMatch] = 0.0
        };
        var defaultLocation = RecommendationFactors.DefaultWeights[RecommendationFactors.LocationMatch];

        var liked = new DynamicScoringWeights();
        AdaptiveLearningService.UpdateWeights(liked, factors, error: 0.5, isFirstFeedback: true, success: 1.0);

        var disliked = new DynamicScoringWeights();
        AdaptiveLearningService.UpdateWeights(disliked, factors, error: -0.5, isFirstFeedback: true, success: 0.0);

        Assert.True(liked.FactorWeights[RecommendationFactors.LocationMatch] > defaultLocation);
        Assert.True(disliked.FactorWeights[RecommendationFactors.LocationMatch] < defaultLocation);
        Assert.False(liked.FactorWeights.ContainsKey(RecommendationFactors.GenreMatch));
        Assert.True(liked.Adventurousness > 0.5);
        Assert.True(disliked.Adventurousness < 0.5);
        Assert.Equal(1, liked.PositiveFeedbackCount);
        Assert.Equal(0, disliked.PositiveFeedbackCount);
    }

    [Fact]
    public void UpdateWeights_ShouldTreatALikeAndADislikeAsEqualAndOpposite()
    {
        var factors = new Dictionary<string, double> { [RecommendationFactors.GenreMatch] = 0.8 };
        var likeError = AdaptiveLearningService.CalculateSuccess(new RecommendationFeedback { FeedbackType = FeedbackType.Positive }) - 0.5;
        var dislikeError = AdaptiveLearningService.CalculateSuccess(new RecommendationFeedback { FeedbackType = FeedbackType.Negative }) - 0.5;
        var weights = new DynamicScoringWeights();

        AdaptiveLearningService.UpdateWeights(weights, factors, likeError, isFirstFeedback: true, success: 1.0);
        AdaptiveLearningService.UpdateWeights(weights, factors, dislikeError, isFirstFeedback: true, success: 0.0);

        Assert.Equal(-dislikeError, likeError, 6);
        Assert.Equal(RecommendationFactors.DefaultWeights[RecommendationFactors.GenreMatch], weights.FactorWeights[RecommendationFactors.GenreMatch], 6);
    }

    [Fact]
    public void UpdateWeights_ShouldNotChangeAdventurousnessTheUserChose()
    {
        var weights = new DynamicScoringWeights { Adventurousness = 0.2, AdventurousnessSetByUser = true };

        AdaptiveLearningService.UpdateWeights(weights, new Dictionary<string, double> { [RecommendationFactors.Obscurity] = 1 }, 0.5, true, 1);

        Assert.Equal(0.2, weights.Adventurousness);
    }

    [Fact]
    public void TasteProfile_ShouldNormalizeWeightsAndRememberKnownArtists()
    {
        var profile = new TasteProfile();
        profile.AddSeed("The Cure", 2, TasteProfile.SpotifySource);
        profile.AddSeed("Slowdive", 1, TasteProfile.LastFmSource);
        profile.AddGenre("Post Punk", 4);
        profile.AddGenre("shoegaze", 2);

        profile.Normalize();

        Assert.Equal(1.0, profile.SeedArtists["cure"].Weight);
        Assert.Equal(0.5, profile.SeedArtists["slowdive"].Weight);
        Assert.Equal(1.0, profile.GenreWeights["post-punk"]);
        Assert.Equal(0.5, profile.GenreWeights["shoegaze"]);
        Assert.Contains("cure", profile.KnownArtistNames);
        Assert.Equal([TasteProfile.LastFmSource, TasteProfile.SpotifySource], profile.Sources.Order());
    }

    [Theory]
    [InlineData(0.0, 250_000)]
    [InlineData(1.0, 50_000)]
    public void UndergroundListenerLimit_ShouldTightenWithAdventurousness(double adventurousness, int expected)
    {
        Assert.Equal(expected, MusicDiscoveryConstants.UndergroundListenerLimit(adventurousness));
    }
}
