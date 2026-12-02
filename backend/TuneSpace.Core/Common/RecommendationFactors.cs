namespace TuneSpace.Core.Common;

/// <summary>
/// The features every recommendation candidate is scored on. Each value is in [0, 1]; the final score is their
/// weighted average, so weights are comparable and can be learned per user from feedback.
/// </summary>
public static class RecommendationFactors
{
    public const string GenreMatch = "GenreMatch";
    public const string SimilarArtist = "SimilarArtist";
    public const string LocationMatch = "LocationMatch";
    public const string Obscurity = "Obscurity";
    public const string RegisteredBand = "RegisteredBand";
    public const string NewOnPlatform = "NewOnPlatform";
    public const string UpcomingNearby = "UpcomingNearby";
    public const string FanOverlap = "FanOverlap";
    public const string VectorSimilarity = "VectorSimilarity";
    public const string NewRelease = "NewRelease";
    public const string SourceAgreement = "SourceAgreement";
    public const string AIConfidence = "AIConfidence";

    public const double MinWeight = 0.05;
    public const double MaxWeight = 2.0;

    public static IReadOnlyDictionary<string, double> DefaultWeights { get; } = new Dictionary<string, double>
    {
        [GenreMatch] = 1.0,
        [SimilarArtist] = 1.0,
        [LocationMatch] = 0.6,
        [Obscurity] = 0.5,
        [RegisteredBand] = 0.6,
        [NewOnPlatform] = 0.2,
        [UpcomingNearby] = 0.4,
        [FanOverlap] = 0.8,
        [VectorSimilarity] = 0.5,
        [NewRelease] = 0.2,
        [SourceAgreement] = 0.3,
        [AIConfidence] = 0.5,
    };

    public static double GetWeight(IReadOnlyDictionary<string, double>? learnedWeights, string factor)
    {
        if (learnedWeights is not null && learnedWeights.TryGetValue(factor, out var learned))
        {
            return Math.Clamp(learned, MinWeight, MaxWeight);
        }

        return DefaultWeights.TryGetValue(factor, out var weight) ? weight : 0.0;
    }
}

/// <summary>
/// Where a recommendation candidate came from. A candidate can have several sources.
/// </summary>
public static class RecommendationSourceNames
{
    public const string TuneSpace = "TuneSpace";
    public const string FansAlsoFollow = "Fans also follow";
    public const string SimilarArtists = "Similar artists";
    public const string LocalScene = "Local scene";
    public const string Underground = "Underground";
    public const string Vector = "Similar sound";
    public const string AIPick = "AI pick";
}
