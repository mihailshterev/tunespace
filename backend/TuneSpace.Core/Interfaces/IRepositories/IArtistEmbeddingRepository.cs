using Pgvector;
using TuneSpace.Core.Entities;

namespace TuneSpace.Core.Interfaces.IRepositories;

/// <summary>
/// Stores artists with their embeddings and runs vector similarity search over them (pgvector).
/// </summary>
public interface IArtistEmbeddingRepository
{
    Task<ArtistEmbedding?> GetByArtistNameAsync(string artistName);

    Task<ArtistEmbedding?> GetByBandIdAsync(Guid bandId);

    /// <summary>
    /// Returns the artists closest to <paramref name="queryEmbedding"/> with their cosine distance (0 = identical),
    /// considering only vectors produced by <paramref name="embeddingModel"/>.
    /// </summary>
    Task<List<(ArtistEmbedding Artist, double Distance)>> FindNearestAsync(Vector queryEmbedding, string embeddingModel, int limit);

    /// <summary>
    /// Artists without an embedding from <paramref name="embeddingModel"/>: new rows, rows embedded while Ollama was
    /// down, or rows embedded with a previous model.
    /// </summary>
    Task<List<ArtistEmbedding>> GetWithoutEmbeddingAsync(string embeddingModel, int take);

    Task CreateAsync(ArtistEmbedding artistEmbedding);

    /// <summary>
    /// Saves changes made to tracked entities.
    /// </summary>
    Task SaveChangesAsync();

    Task<int> GetCountAsync();
}
