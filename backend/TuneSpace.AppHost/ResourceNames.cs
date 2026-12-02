namespace TuneSpace.AppHost;

/// <summary>
/// Names of the resources the AppHost declares, shared with the AppHost tests.
/// </summary>
public static class ResourceNames
{
    public const string Postgres = "postgres";
    public const string Database = "tunespace-db";
    public const string Ollama = "ollama";
    public const string OllamaModel = "ollama-model";
    public const string OllamaEmbeddingModel = "ollama-embedding-model";
    public const string Api = "api";
    public const string Frontend = "frontend";

    /// <summary>
    /// The connection string name the API reads (<c>ConnectionStrings:DefaultConnection</c>).
    /// </summary>
    public const string ApiConnectionName = "DefaultConnection";
}
