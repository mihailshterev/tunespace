using Pgvector;
using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// Text to describe an artist for embedding.
/// </summary>
public sealed record ArtistDocument(string Name, IReadOnlyList<string> Genres, string? Location, string? Description);

/// <summary>
/// Turns artists and listener tastes into vectors with the configured embedding model (EmbeddingGemma 2 by default).
/// Artists are embedded as documents and tastes as queries, using the model's task prompts, so a taste vector lands
/// near the artists that match it. Every method returns null when the model is unavailable.
/// </summary>
public interface IEmbeddingService
{
    /// <summary>The model that produces the vectors, stored next to each embedding.</summary>
    string ModelName { get; }

    Task<Vector?> EmbedArtistAsync(ArtistDocument artist, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Vector?>> EmbedArtistsAsync(IReadOnlyList<ArtistDocument> artists, CancellationToken cancellationToken = default);

    Task<Vector?> EmbedTasteProfileAsync(TasteProfile profile, CancellationToken cancellationToken = default);

    double CalculateSimilarity(Vector embedding1, Vector embedding2);
}
