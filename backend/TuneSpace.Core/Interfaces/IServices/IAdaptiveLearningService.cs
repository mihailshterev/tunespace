using TuneSpace.Core.Entities;
using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// Learns each user's scoring weights, adventurousness and genre preferences from how they react to recommendations.
/// Every recommendation shown is logged as an impression with its scoring factors; feedback is attached to the
/// impression it refers to, so weights move in the direction of the factors that produced a hit or a miss.
/// </summary>
public interface IAdaptiveLearningService
{
    Task<DynamicScoringWeights> GetUserScoringWeightsAsync(Guid userId);

    /// <summary>
    /// Stores the user's own adventurousness choice; learning no longer changes it afterwards.
    /// </summary>
    Task SetAdventurousnessAsync(Guid userId, double adventurousness);

    Task RecordImpressionsAsync(Guid userId, IReadOnlyList<BandModel> recommendations);

    /// <summary>
    /// Normalized artist names shown to the user within <paramref name="period"/>, with when they were last shown.
    /// </summary>
    Task<Dictionary<string, DateTime>> GetRecentlyRecommendedAsync(Guid userId, TimeSpan period);

    /// <summary>
    /// Records a reaction: like, dislike, rating, or an implicit signal (click, play, follow, share, save).
    /// </summary>
    Task ProcessInteractionAsync(Guid userId, RecommendationInteraction interaction);

    /// <summary>
    /// Re-estimates the user's weights from the last month of feedback and prunes old impressions.
    /// </summary>
    Task TriggerPeriodicAdaptationAsync(Guid userId);
}
