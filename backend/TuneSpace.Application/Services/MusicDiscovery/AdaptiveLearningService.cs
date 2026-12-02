using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TuneSpace.Core.Common;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class AdaptiveLearningService(
    TuneSpaceDbContext dbContext,
    ILogger<AdaptiveLearningService> logger) : IAdaptiveLearningService
{
    private readonly TuneSpaceDbContext _dbContext = dbContext;
    private readonly ILogger<AdaptiveLearningService> _logger = logger;

    private const double LearningRate = 0.05;
    private const double AdventurousnessRate = 0.03;
    private static readonly TimeSpan ImpressionMatchWindow = TimeSpan.FromDays(30);
    private static readonly TimeSpan ImpressionRetention = TimeSpan.FromDays(90);

    async Task<DynamicScoringWeights> IAdaptiveLearningService.GetUserScoringWeightsAsync(Guid userId)
    {
        return await GetOrCreateWeightsAsync(userId);
    }

    async Task IAdaptiveLearningService.SetAdventurousnessAsync(Guid userId, double adventurousness)
    {
        var weights = await GetOrCreateWeightsAsync(userId);
        weights.Adventurousness = Math.Clamp(adventurousness, 0, 1);
        weights.AdventurousnessSetByUser = true;
        weights.LastUpdated = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
    }

    async Task IAdaptiveLearningService.RecordImpressionsAsync(Guid userId, IReadOnlyList<BandModel> recommendations)
    {
        var now = DateTime.UtcNow;

        _dbContext.RecommendationFeedbacks.AddRange(recommendations.Select(band => new RecommendationFeedback
        {
            UserId = userId,
            BandId = band.Id ?? string.Empty,
            BandName = band.Name,
            RecommendedGenres = [.. band.Genres.Take(10)],
            InitialScore = band.RelevanceScore,
            ScoringFactors = band.ScoringFactors,
            Source = string.Join(",", band.Sources),
            RecommendedAt = now,
            LastUpdated = now
        }));

        await _dbContext.SaveChangesAsync();
    }

    async Task<Dictionary<string, DateTime>> IAdaptiveLearningService.GetRecentlyRecommendedAsync(Guid userId, TimeSpan period)
    {
        var since = DateTime.UtcNow - period;
        var shown = await _dbContext.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.RecommendedAt > since)
            .Select(f => new { f.BandName, f.RecommendedAt })
            .ToListAsync();

        return shown
            .GroupBy(f => MusicTextNormalizer.NormalizeArtistName(f.BandName))
            .ToDictionary(g => g.Key, g => g.Max(f => f.RecommendedAt), StringComparer.Ordinal);
    }

    async Task IAdaptiveLearningService.ProcessInteractionAsync(Guid userId, RecommendationInteraction interaction)
    {
        var now = DateTime.UtcNow;
        var since = now - ImpressionMatchWindow;
        var bandName = interaction.ArtistName.Trim();
        var bandNamePattern = LikePattern.Escape(bandName);

        var impression = await _dbContext.RecommendationFeedbacks
            .Where(f => f.UserId == userId && f.RecommendedAt > since
                && EF.Functions.ILike(f.BandName, bandNamePattern, LikePattern.EscapeCharacter))
            .OrderByDescending(f => f.RecommendedAt)
            .FirstOrDefaultAsync();

        if (impression is null)
        {
            // Implicit signals (e.g. following a band found elsewhere) only count for something that was recommended.
            if (!IsExplicitInteraction(interaction.InteractionType))
            {
                return;
            }

            impression = new RecommendationFeedback
            {
                UserId = userId,
                BandName = bandName,
                RecommendedGenres = [.. interaction.Genres.Take(10)],
                RecommendedAt = now
            };
            _dbContext.RecommendationFeedbacks.Add(impression);
        }

        var isFirstFeedback = impression.FeedbackAt is null;
        var previousSuccess = impression.CalculatedSuccess;
        var isExplicit = ApplyInteraction(impression, interaction);

        impression.FeedbackAt = now;
        impression.LastUpdated = now;
        impression.CalculatedSuccess = CalculateSuccess(impression);

        if (impression.RecommendedGenres.Count == 0 && interaction.Genres.Count > 0)
        {
            impression.RecommendedGenres = [.. interaction.Genres.Take(10)];
        }

        // Explicit reactions are judged against a neutral 0.5; implicit signals only add what they changed.
        var error = isExplicit ? impression.CalculatedSuccess - 0.5 : impression.CalculatedSuccess - previousSuccess;

        var weights = await GetOrCreateWeightsAsync(userId);
        UpdateWeights(weights, impression.ScoringFactors, error, isFirstFeedback, impression.CalculatedSuccess);

        if (isExplicit && impression.FeedbackType is FeedbackType.Positive or FeedbackType.Negative)
        {
            await UpdateGenrePreferencesAsync(userId, impression.RecommendedGenres, impression.FeedbackType, now);
        }

        await _dbContext.SaveChangesAsync();
    }

    async Task IAdaptiveLearningService.TriggerPeriodicAdaptationAsync(Guid userId)
    {
        var weights = await GetOrCreateWeightsAsync(userId);
        var now = DateTime.UtcNow;

        var staleBefore = now - ImpressionRetention;
        await _dbContext.RecommendationFeedbacks
            .Where(f => f.UserId == userId && f.FeedbackAt == null && f.RecommendedAt < staleBefore)
            .ExecuteDeleteAsync();

        if ((now - weights.LastAdaptation).TotalDays < 7)
        {
            return;
        }

        var since = now.AddDays(-30);
        var feedback = await _dbContext.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.FeedbackAt != null && f.RecommendedAt > since)
            .Select(f => new { f.ScoringFactors, f.CalculatedSuccess })
            .ToListAsync();

        if (feedback.Count >= 10)
        {
            var meanSuccess = feedback.Average(f => f.CalculatedSuccess);

            foreach (var factor in RecommendationFactors.DefaultWeights.Keys)
            {
                double weightedError = 0, exposure = 0;
                foreach (var item in feedback)
                {
                    if (item.ScoringFactors.TryGetValue(factor, out var value))
                    {
                        weightedError += value * (item.CalculatedSuccess - meanSuccess);
                        exposure += value;
                    }
                }

                if (exposure >= 1)
                {
                    var current = RecommendationFactors.GetWeight(weights.FactorWeights, factor);
                    weights.FactorWeights[factor] = Math.Clamp(
                        current * (1 + (weightedError / exposure)), RecommendationFactors.MinWeight, RecommendationFactors.MaxWeight);
                }
            }

            // FactorWeights is stored as JSON; reassigning marks it as changed.
            weights.FactorWeights = new Dictionary<string, double>(weights.FactorWeights);
        }

        weights.LastAdaptation = now;
        weights.LastUpdated = now;
        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Completed periodic adaptation for a user with {FeedbackCount} feedback items", feedback.Count);
    }

    internal static double CalculateSuccess(RecommendationFeedback feedback)
    {
        double success = 0;

        if (feedback.ExplicitRating > 0)
        {
            success += feedback.ExplicitRating / 5.0 * 0.6;
        }

        if (feedback.Clicked) success += 0.1;
        if (feedback.PlayedTrack) success += 0.15;
        if (feedback.FollowedBand) success += 0.3;
        if (feedback.SharedRecommendation) success += 0.25;
        if (feedback.SavedForLater) success += 0.2;

        success += feedback.FeedbackType switch
        {
            FeedbackType.Positive => 0.6,
            FeedbackType.Negative => -1.0,
            _ => 0.0
        };

        return Math.Clamp(success, 0, 1);
    }

    internal static bool IsExplicitInteraction(string interactionType)
    {
        return interactionType.Trim().ToLowerInvariant() is "like" or "thumbs_up" or "positive" or "dislike" or "thumbs_down"
            or "negative" or "not_interested" or "rating" or "explicit";
    }

    /// <summary>
    /// Applies an interaction to the stored feedback. Returns whether it was an explicit judgement.
    /// </summary>
    internal static bool ApplyInteraction(RecommendationFeedback feedback, RecommendationInteraction interaction)
    {
        switch (interaction.InteractionType.Trim().ToLowerInvariant())
        {
            case "like" or "thumbs_up" or "positive":
                feedback.FeedbackType = FeedbackType.Positive;
                return true;
            case "dislike" or "thumbs_down" or "negative" or "not_interested":
                feedback.FeedbackType = FeedbackType.Negative;
                return true;
            case "rating" or "explicit":
                feedback.ExplicitRating = Math.Clamp(interaction.Rating, 0, 5);
                feedback.FeedbackType = interaction.Rating switch
                {
                    >= 4 => FeedbackType.Positive,
                    > 0 and <= 2 => FeedbackType.Negative,
                    _ => FeedbackType.Explicit
                };
                return true;
            case "click":
                feedback.Clicked = true;
                return false;
            case "play":
                feedback.PlayedTrack = true;
                return false;
            case "follow":
                feedback.FollowedBand = true;
                return false;
            case "share":
                feedback.SharedRecommendation = true;
                return false;
            case "save":
                feedback.SavedForLater = true;
                return false;
            default:
                return false;
        }
    }

    internal static void UpdateWeights(DynamicScoringWeights weights, IReadOnlyDictionary<string, double> factors, double error, bool isFirstFeedback, double success)
    {
        if (isFirstFeedback)
        {
            weights.RecommendationCount++;
            if (success > 0.5)
            {
                weights.PositiveFeedbackCount++;
            }

            weights.SuccessRate = (double)weights.PositiveFeedbackCount / weights.RecommendationCount;
        }

        if (factors.Count > 0 && error != 0)
        {
            var updated = new Dictionary<string, double>(weights.FactorWeights);
            foreach (var (factor, value) in factors)
            {
                if (!RecommendationFactors.DefaultWeights.ContainsKey(factor) || value <= 0)
                {
                    continue;
                }

                var current = RecommendationFactors.GetWeight(weights.FactorWeights, factor);
                updated[factor] = Math.Clamp(current + (LearningRate * error * value), RecommendationFactors.MinWeight, RecommendationFactors.MaxWeight);
            }

            weights.FactorWeights = updated;

            // Liking obscure picks nudges the user towards adventurous; disliking them nudges back.
            if (!weights.AdventurousnessSetByUser && factors.TryGetValue(RecommendationFactors.Obscurity, out var obscurity))
            {
                weights.Adventurousness = Math.Clamp(
                    weights.Adventurousness + (AdventurousnessRate * error * ((obscurity - 0.5) * 2)), 0.1, 0.9);
            }
        }

        weights.LastUpdated = DateTime.UtcNow;
    }

    private async Task<DynamicScoringWeights> GetOrCreateWeightsAsync(Guid userId)
    {
        var weights = await _dbContext.DynamicScoringWeights.FirstOrDefaultAsync(w => w.UserId == userId);

        if (weights is null)
        {
            weights = new DynamicScoringWeights { UserId = userId };
            _dbContext.DynamicScoringWeights.Add(weights);
            await _dbContext.SaveChangesAsync();
        }

        return weights;
    }

    private async Task UpdateGenrePreferencesAsync(Guid userId, IReadOnlyList<string> genres, FeedbackType feedbackType, DateTime now)
    {
        var feedbackValue = feedbackType == FeedbackType.Positive ? 1.0 : -0.5;

        foreach (var genre in MusicTextNormalizer.NormalizeGenres(genres))
        {
            var evolution = await _dbContext.GenreEvolutions.FirstOrDefaultAsync(ge => ge.UserId == userId && ge.Genre == genre);

            if (evolution is null)
            {
                _dbContext.GenreEvolutions.Add(new GenreEvolution
                {
                    UserId = userId,
                    Genre = genre,
                    CurrentPreference = feedbackValue,
                    FirstEncountered = now,
                    LastUpdated = now
                });
                continue;
            }

            evolution.PreviousPreference = evolution.CurrentPreference;
            var days = (now - evolution.LastUpdated).TotalDays;
            evolution.CurrentPreference = (0.3 * feedbackValue) + (0.7 * evolution.CurrentPreference);
            evolution.PreferenceChange = evolution.CurrentPreference - evolution.PreviousPreference;
            evolution.PreferenceVelocity = days > 0 ? evolution.PreferenceChange / days : evolution.PreferenceVelocity;
            evolution.EncounterCount++;
            evolution.LastUpdated = now;
        }
    }
}
