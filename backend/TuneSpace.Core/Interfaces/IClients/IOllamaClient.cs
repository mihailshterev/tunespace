using System.Text.Json;

namespace TuneSpace.Core.Interfaces.IClients;

/// <summary>
/// Client for the local Ollama server: text generation with structured (JSON schema) output, and embeddings.
/// </summary>
public interface IOllamaClient
{
    /// <summary>The configured embedding model.</summary>
    string EmbeddingModel { get; }

    /// <summary>
    /// Generates a response constrained to <paramref name="jsonSchema"/> and returns the JSON document,
    /// or null when the server or model is unavailable.
    /// </summary>
    Task<JsonDocument?> GenerateJsonAsync(string prompt, object jsonSchema, CancellationToken cancellationToken = default);

    /// <summary>
    /// Embeds the inputs with the configured embedding model. Returns null when the server or model is unavailable.
    /// The inputs should already carry the model's task prompt (see <c>IEmbeddingService</c>).
    /// </summary>
    Task<IReadOnlyList<float[]>?> EmbedAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken = default);
}
