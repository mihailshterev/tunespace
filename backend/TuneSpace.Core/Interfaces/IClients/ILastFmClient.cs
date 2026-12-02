using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IClients;

/// <summary>
/// An artist Last.fm considers similar, with its similarity (0-1).
/// </summary>
public sealed record SimilarArtistMatch(string Name, double Match);

/// <summary>
/// An artist from a Last.fm user's listening history.
/// </summary>
public sealed record LastFmUserArtist(string Name, int PlayCount);

/// <summary>
/// Provides methods for interacting with the Last.fm API to retrieve music artist/band information.
/// </summary>
public interface ILastFmClient
{
    /// <summary>
    /// Whether Last.fm may be called. Off by default: since 1 December 2026 the Last.fm read API requires the key
    /// owner to have Last.fm Pro (see <c>LastFmOptions.Enabled</c>).
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Retrieves listener counts and tags for an artist. Returns a model with only the name when Last.fm doesn't know it.
    /// </summary>
    Task<BandModel> GetBandDataAsync(string bandName);

    /// <summary>
    /// Retrieves artists similar to <paramref name="bandName"/>, most similar first, with their similarity.
    /// </summary>
    Task<List<SimilarArtistMatch>> GetSimilarArtistsAsync(string bandName, int limit);

    /// <summary>
    /// Retrieves artists tagged with <paramref name="tag"/>. Later pages hold progressively less-known artists.
    /// </summary>
    Task<List<string>> GetTopArtistsByTagAsync(string tag, int page, int limit);

    /// <summary>
    /// Retrieves a Last.fm user's most played artists over <paramref name="period"/>
    /// (overall, 7day, 1month, 3month, 6month, 12month).
    /// </summary>
    Task<List<LastFmUserArtist>> GetUserTopArtistsAsync(string username, string period, int limit);

    /// <summary>
    /// Returns the canonical username when the Last.fm account exists, otherwise null.
    /// </summary>
    Task<string?> GetUsernameAsync(string username);
}
