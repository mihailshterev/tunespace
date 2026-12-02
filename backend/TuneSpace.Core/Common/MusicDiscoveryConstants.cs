namespace TuneSpace.Core.Common;

/// <summary>
/// Tuning constants for the recommendation engine.
/// </summary>
public static class MusicDiscoveryConstants
{
    public const int DefaultRecommendations = 30;
    public const int MaxRecommendations = 50;

    /// <summary>Share of the list reserved for relevant TuneSpace bands, spread through it.</summary>
    public const double MinRegisteredBandShare = 0.3;

    /// <summary>External candidates looked up on Last.fm per request, to bound API calls.</summary>
    public const int MaxEnrichedCandidates = 90;

    /// <summary>
    /// External artists above this many Last.fm listeners are too mainstream for the platform. Adventurous users
    /// get a stricter limit (see <see cref="UndergroundListenerLimit"/>).
    /// </summary>
    public const int MaxLastFmListenersForUnderground = 250_000;
    public const int MinLastFmListenersLimit = 50_000;

    public const int AIRerankCandidates = 25;
    public const int AIMaxSuggestions = 5;
    public const double AISuggestionConfidence = 0.7;

    public static readonly TimeSpan RecommendationCooldown = TimeSpan.FromDays(7);
    public static readonly TimeSpan ResultCacheDuration = TimeSpan.FromMinutes(20);

    public static int UndergroundListenerLimit(double adventurousness)
    {
        var range = MaxLastFmListenersForUnderground - MinLastFmListenersLimit;
        return MaxLastFmListenersForUnderground - (int)(range * Math.Clamp(adventurousness, 0, 1));
    }
}
