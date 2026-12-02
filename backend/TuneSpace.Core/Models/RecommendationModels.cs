namespace TuneSpace.Core.Models;

/// <summary>
/// What the user asked for. Every field is optional; the taste profile fills the gaps.
/// </summary>
public sealed record RecommendationRequest
{
    /// <summary>Genres the user picked explicitly.</summary>
    public IReadOnlyList<string> Genres { get; init; } = [];

    /// <summary>Artists the user named as references.</summary>
    public IReadOnlyList<string> PreferredArtists { get; init; } = [];

    public string? Location { get; init; }

    /// <summary>0 = familiar, 1 = adventurous. Null uses the saved or learned value.</summary>
    public double? Adventurousness { get; init; }

    /// <summary>Whether artists the user already listens to or follows may be recommended.</summary>
    public bool IncludeKnownArtists { get; init; }

    public int MaxResults { get; init; } = 30;

    /// <summary>Rerank and explain with the language model, and let it suggest a few extra artists.</summary>
    public bool UseAI { get; init; }
}

/// <summary>
/// The recommendations plus what they were based on, so the UI can explain them.
/// </summary>
public sealed record RecommendationResult(
    List<BandModel> Recommendations,
    IReadOnlyCollection<string> ProfileSources,
    double Adventurousness,
    string Location,
    bool UsedAI)
{
    /// <summary>Cover images of the registered bands, keyed by band ID. Loaded per request, never cached.</summary>
    public IReadOnlyDictionary<string, byte[]> CoverImages { get; init; } = new Dictionary<string, byte[]>();
}

/// <summary>
/// One user interaction with a recommendation.
/// </summary>
public sealed record RecommendationInteraction(string ArtistName, string InteractionType, double Rating, IReadOnlyList<string> Genres);

/// <summary>
/// Aggregated, anonymous insights for a band about who its recommendations reach.
/// </summary>
public sealed record AudienceInsights(
    int Followers,
    int PotentialFans,
    int TimesRecommended,
    int PositiveReactions,
    IReadOnlyList<NamedCount> TopFanGenres,
    IReadOnlyList<NamedCount> PotentialFanLocations,
    IReadOnlyList<NamedCount> FansAlsoFollow);

public sealed record NamedCount(string Name, int Count);
