using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// Fills in listener counts, genres and links for external candidates from Last.fm.
/// </summary>
public interface IDataEnrichmentService
{
    /// <summary>
    /// False while Last.fm is switched off (its API is Pro-only since 1 December 2026); enrichment and verification
    /// then do nothing.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Enriches every candidate that isn't a registered TuneSpace band, in place.
    /// </summary>
    Task EnrichAsync(IReadOnlyList<BandModel> bands, CancellationToken cancellationToken = default);

    /// <summary>
    /// Looks an artist up on Last.fm. Returns null when Last.fm doesn't know it, which is how invented names are caught.
    /// </summary>
    Task<BandModel?> VerifyArtistAsync(string artistName);
}
