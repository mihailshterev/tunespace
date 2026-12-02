using Pgvector;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Application.Services;

/// <summary>
/// Embeds text through Ollama. EmbeddingGemma 2 expects task prompts: documents as "title: {title} | text: {content}"
/// and search queries as "task: search result | query: {content}".
/// </summary>
internal class EmbeddingService(IOllamaClient ollamaClient) : IEmbeddingService
{
    private readonly IOllamaClient _ollamaClient = ollamaClient;

    string IEmbeddingService.ModelName => _ollamaClient.EmbeddingModel;

    async Task<Vector?> IEmbeddingService.EmbedArtistAsync(ArtistDocument artist, CancellationToken cancellationToken)
    {
        var vectors = await ((IEmbeddingService)this).EmbedArtistsAsync([artist], cancellationToken);
        return vectors.Count > 0 ? vectors[0] : null;
    }

    async Task<IReadOnlyList<Vector?>> IEmbeddingService.EmbedArtistsAsync(IReadOnlyList<ArtistDocument> artists, CancellationToken cancellationToken)
    {
        if (artists.Count == 0)
        {
            return [];
        }

        var embeddings = await _ollamaClient.EmbedAsync([.. artists.Select(BuildArtistDocument)], cancellationToken);

        return embeddings is null
            ? [.. artists.Select(_ => (Vector?)null)]
            : [.. embeddings.Select(ToVector)];
    }

    async Task<Vector?> IEmbeddingService.EmbedTasteProfileAsync(TasteProfile profile, CancellationToken cancellationToken)
    {
        if (profile.IsEmpty)
        {
            return null;
        }

        var parts = new List<string>();

        var seeds = profile.TopSeeds(15).Select(seed => seed.Name).ToList();
        if (seeds.Count > 0)
        {
            parts.Add($"artists like {string.Join(", ", seeds)}");
        }

        var genres = profile.TopGenres(10);
        if (genres.Count > 0)
        {
            parts.Add($"genres: {string.Join(", ", genres)}");
        }

        if (!profile.Location.IsEmpty)
        {
            parts.Add($"from {profile.Location}");
        }

        var embeddings = await _ollamaClient.EmbedAsync([$"task: search result | query: {string.Join("; ", parts)}"], cancellationToken);
        return embeddings is { Count: > 0 } ? ToVector(embeddings[0]) : null;
    }

    double IEmbeddingService.CalculateSimilarity(Vector embedding1, Vector embedding2)
    {
        var a = embedding1.Memory.Span;
        var b = embedding2.Memory.Span;

        if (a.Length != b.Length || a.Length == 0)
        {
            return 0;
        }

        double dot = 0, magnitudeA = 0, magnitudeB = 0;
        for (var i = 0; i < a.Length; i++)
        {
            dot += a[i] * b[i];
            magnitudeA += a[i] * a[i];
            magnitudeB += b[i] * b[i];
        }

        return magnitudeA == 0 || magnitudeB == 0 ? 0 : dot / (Math.Sqrt(magnitudeA) * Math.Sqrt(magnitudeB));
    }

    private static string BuildArtistDocument(ArtistDocument artist)
    {
        var parts = new List<string>();

        if (artist.Genres.Count > 0)
        {
            parts.Add($"Genres: {string.Join(", ", artist.Genres.Take(10))}");
        }

        if (!string.IsNullOrWhiteSpace(artist.Location))
        {
            parts.Add($"From: {artist.Location}");
        }

        if (!string.IsNullOrWhiteSpace(artist.Description))
        {
            var description = artist.Description.Length > 600 ? artist.Description[..600] : artist.Description;
            parts.Add(description);
        }

        return $"title: {artist.Name} | text: {(parts.Count > 0 ? string.Join(". ", parts) : artist.Name)}";
    }

    private static Vector? ToVector(float[] values)
    {
        return values.Length == 0 ? null : new Vector(values);
    }
}
