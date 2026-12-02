using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// Builds a user's taste profile from every available signal, and manages the Last.fm account link.
/// </summary>
public interface ITasteProfileService
{
    /// <summary>
    /// False while Last.fm is switched off (its API is Pro-only since 1 December 2026).
    /// </summary>
    bool IsLastFmAvailable { get; }

    Task<TasteProfile> BuildAsync(Guid userId, string? spotifyAccessToken, RecommendationRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Links a public Last.fm account. Returns the canonical username, or null when the account doesn't exist.
    /// </summary>
    Task<string?> LinkLastFmAsync(Guid userId, string username);

    Task UnlinkLastFmAsync(Guid userId);

    Task<string?> GetLastFmUsernameAsync(Guid userId);
}
