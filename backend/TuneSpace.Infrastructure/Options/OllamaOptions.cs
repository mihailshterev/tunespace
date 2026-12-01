namespace TuneSpace.Infrastructure.Options;

/// <summary>
/// Where the Ollama server runs and which model generates recommendations. The defaults match a locally installed
/// Ollama; the Aspire AppHost points them at its Ollama container.
/// </summary>
public class OllamaOptions
{
    public string Endpoint { get; set; } = "http://localhost:11434";

    public string Model { get; set; } = "gemma3:1b";
}
