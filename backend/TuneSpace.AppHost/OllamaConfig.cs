namespace TuneSpace.AppHost;

/// <summary>
/// The Ollama server and its models: <see cref="Model"/> reranks and explains recommendations, and
/// <see cref="EmbeddingModel"/> powers the similar-sound search. Both are pulled into the data volume on the first run.
/// GPU acceleration needs the NVIDIA container toolkit, so it is opt-in via <see cref="UseGpuKey"/>.
/// </summary>
public static class OllamaConfig
{
    /// <summary>
    /// The Ollama server image, pinned by digest. The hosting integration's default image is too old to pull
    /// Gemma 4 (needs Ollama 0.20+) or EmbeddingGemma 2, failing with "412: requires a newer version of Ollama".
    /// </summary>
    public const string Image = "ollama/ollama";
    /// <summary>The release the digest belongs to; Aspire pulls by digest, so the tag is informational.</summary>
    public const string Tag = "0.40.19";
    public const string Digest = "7e8c7ba387b11b09dcce1eff1118b1ab433564ed263434a7730c209f2ee346f4";

    public const string Model = "gemma4:e2b";

    /// <summary>
    /// EmbeddingGemma 2. Must produce 768-dimensional vectors to match the database. "embeddinggemma-2:270m" is a lighter,
    /// text-only alternative. After a change the API re-embeds every artist in the background.
    /// </summary>
    public const string EmbeddingModel = "embeddinggemma-2:740m";
    public const string UseGpuKey = "Ollama:UseGpu";
}
