namespace TuneSpace.Infrastructure.Options;

/// <summary>
/// Where the Ollama server runs and which models it uses. The defaults match a locally installed Ollama; the Aspire
/// AppHost points them at its Ollama container.
/// </summary>
public class OllamaOptions
{
    public string Endpoint { get; set; } = "http://localhost:11434";

    /// <summary>The model that reranks and explains recommendations.</summary>
    public string Model { get; set; } = "gemma4:e2b";

    /// <summary>
    /// The embedding model. Must produce 768-dimensional vectors to match the database columns
    /// (EmbeddingGemma 2 and the original EmbeddingGemma both do). After a change, artists embedded with the previous
    /// model are left out of searches until the background indexer has re-embedded them.
    /// </summary>
    public string EmbeddingModel { get; set; } = "embeddinggemma-2:740m";

    /// <summary>How long a generation may take before the recommendations continue without the AI step.</summary>
    public int GenerateTimeoutSeconds { get; set; } = 300;
}
