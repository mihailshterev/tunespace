namespace TuneSpace.Core.DTOs.Responses.MusicDiscovery;

/// <summary>
/// A recommended artist as the client sees it.
/// </summary>
/// <param name="ConfidenceScore">The AI's confidence when it reranked the list, otherwise the relevance.</param>
/// <param name="IsEnhancedAI">Whether the AI reranker scored this recommendation.</param>
public record RecommendationItemResponse(
    string? Id,
    string Name,
    string? Description,
    List<string> Genres,
    string Location,
    int Listeners,
    string ImageUrl,
    byte[] CoverImage,
    string ExternalUrl,
    Dictionary<string, string> ExternalUrls,
    bool IsRegistered,
    bool IsNewRelease,
    double RelevanceScore,
    double ConfidenceScore,
    List<string> Sources,
    List<string> Reasons,
    DateTime? NextEventDate,
    string? NextEventLocation,
    bool IsEnhancedAI);

public record RecommendationsResponse(
    string Message,
    bool HasSpotifyConnection,
    bool UsedAI,
    IReadOnlyCollection<string> ProfileSources,
    double Adventurousness,
    string? Location,
    int TotalRecommendations,
    DateTime ProcessedAt,
    List<RecommendationItemResponse> Recommendations);

/// <param name="LastFmAvailable">False while Last.fm is switched off (its API is Pro-only since 1 December 2026).</param>
public record DiscoverySettingsResponse(double Adventurousness, bool AdventurousnessSetByUser, string? LastFmUsername, bool LastFmAvailable);
