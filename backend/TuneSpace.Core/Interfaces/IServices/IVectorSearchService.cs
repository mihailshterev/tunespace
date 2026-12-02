using TuneSpace.Core.Entities;
using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// Semantic search over the artist index: registered TuneSpace bands plus external artists seen by the recommender.
/// </summary>
public interface IVectorSearchService
{
    /// <summary>
    /// Finds indexed artists whose embedding is closest to the user's taste, and saves the user's
    /// recommendation context (taste embedding, top genres and artists, location).
    /// </summary>
    Task<List<BandModel>> FindSimilarToProfileAsync(TasteProfile profile, int limit, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds an external artist to the index if it isn't there yet.
    /// </summary>
    Task IndexArtistAsync(BandModel artist, string dataSource, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds or refreshes a registered band in the index.
    /// </summary>
    Task IndexRegisteredBandAsync(Band band, CancellationToken cancellationToken = default);

    /// <summary>
    /// Embeds up to <paramref name="batchSize"/> indexed artists that have no embedding yet. Returns how many were embedded.
    /// </summary>
    Task<int> EmbedMissingAsync(int batchSize, CancellationToken cancellationToken = default);
}
