using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// The recommendation engine: builds the user's taste profile, gathers candidates from every source, scores them on
/// shared features with learned weights, optionally reranks and explains them with the language model, and picks a
/// diverse list that keeps TuneSpace bands and the local scene visible.
/// </summary>
public interface IMusicDiscoveryService
{
    Task<RecommendationResult> GetRecommendationsAsync(
        Guid userId,
        string? spotifyAccessToken,
        RecommendationRequest request,
        CancellationToken cancellationToken = default);

    Task TrackInteractionsAsync(Guid userId, IReadOnlyList<RecommendationInteraction> interactions);
}
