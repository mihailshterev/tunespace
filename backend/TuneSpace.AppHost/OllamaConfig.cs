namespace TuneSpace.AppHost;

/// <summary>
/// The Ollama server and the model the API's recommendations prompt. The model is pulled into the data volume on the
/// first run. GPU acceleration needs the NVIDIA container toolkit, so it is opt-in via <see cref="UseGpuKey"/>.
/// </summary>
public static class OllamaConfig
{
    public const string Model = "gemma3:1b";
    public const string UseGpuKey = "Ollama:UseGpu";
}
