using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// Scores every candidate on the same features (see <c>RecommendationFactors</c>) and picks a diverse final list.
/// </summary>
public interface IRecommendationScoringService
{
    /// <summary>
    /// Sets <see cref="BandModel.ScoringFactors"/> and <see cref="BandModel.RelevanceScore"/> (0-1) on every candidate.
    /// </summary>
    /// <param name="recentlyRecommended">Normalized artist name to when it was last shown; recent ones are damped.</param>
    void Score(
        IReadOnlyList<BandModel> candidates,
        TasteProfile profile,
        IReadOnlyDictionary<string, double>? learnedWeights,
        IReadOnlyDictionary<string, DateTime> recentlyRecommended);

    /// <summary>
    /// Picks up to <paramref name="count"/> candidates balancing relevance against genre variety (maximal marginal
    /// relevance), spreading at least <paramref name="minRegisteredShare"/> of TuneSpace bands through the list.
    /// </summary>
    /// <param name="diversity">0 = pure relevance, 1 = maximum variety.</param>
    List<BandModel> SelectDiverse(IReadOnlyList<BandModel> candidates, int count, double diversity, double minRegisteredShare);
}
