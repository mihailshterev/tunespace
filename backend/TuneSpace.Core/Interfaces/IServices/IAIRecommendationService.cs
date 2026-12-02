using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// The language model's view of a candidate: how well it fits (0-1) and why, in one sentence.
/// </summary>
public sealed record AIRanking(double Score, string Reason);

/// <summary>
/// An artist the model suggested that wasn't among the candidates. Must be verified before use.
/// </summary>
public sealed record AISuggestion(string Name, string Reason);

public sealed record AIRerankResult(IReadOnlyDictionary<string, AIRanking> Rankings, IReadOnlyList<AISuggestion> Suggestions);

/// <summary>
/// Uses the local language model to rerank and explain grounded candidates, and to suggest a few extra artists.
/// The model never decides on its own what is recommended: candidates come from real data sources, and its
/// suggestions are verified against Last.fm by the caller.
/// </summary>
public interface IAIRecommendationService
{
    /// <summary>
    /// Returns rankings keyed by normalized artist name, or null when the model is unavailable.
    /// </summary>
    Task<AIRerankResult?> RerankAndExplainAsync(
        TasteProfile profile,
        IReadOnlyList<BandModel> candidates,
        int maxSuggestions,
        CancellationToken cancellationToken = default);
}
