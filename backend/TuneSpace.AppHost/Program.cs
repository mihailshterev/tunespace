using Microsoft.Extensions.Configuration;
using TuneSpace.AppHost;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres(ResourceNames.Postgres)
    .WithImage(PostgresConfig.Image, PostgresConfig.Tag)
    .WithImageSHA256(PostgresConfig.Digest);

postgres.WithVolume(VolumeNameGenerator.Generate(postgres, "data"), PostgresConfig.DataPath);

var database = postgres.AddDatabase(ResourceNames.Database, PostgresConfig.DatabaseName);

// Local inference for the AI recommendations. Optional: the API starts once the server is up, without waiting for
// the model download, and the recommendation features fall back until the model is ready.
var ollama = builder.AddOllama(ResourceNames.Ollama)
    .WithImage(OllamaConfig.Image, OllamaConfig.Tag)
    .WithImageSHA256(OllamaConfig.Digest)
    .WithDataVolume();

if (builder.Configuration.GetValue(OllamaConfig.UseGpuKey, defaultValue: false))
{
    ollama.WithGPUSupport();
}

ollama.AddModel(ResourceNames.OllamaModel, OllamaConfig.Model);
ollama.AddModel(ResourceNames.OllamaEmbeddingModel, OllamaConfig.EmbeddingModel);

// Generated once and persisted in the AppHost's user secrets, so sign-ins survive restarts.
var jwtSecret = builder.AddParameter(
    "jwt-secret",
    new GenerateParameterDefault { MinLength = 64, Special = false },
    secret: true,
    persist: true);

var api = builder.AddProject<Projects.TuneSpace_Api>(ResourceNames.Api, launchProfileName: "http")
    .WithReference(database, ResourceNames.ApiConnectionName).WaitFor(database)
    .WithEnvironment("Jwt__Secret", jwtSecret)
    .WithEnvironment("Ollama__Endpoint", ollama.GetEndpoint("http")).WaitFor(ollama)
    .WithEnvironment("Ollama__Model", OllamaConfig.Model)
    .WithEnvironment("Ollama__EmbeddingModel", OllamaConfig.EmbeddingModel)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints()
    .WithUrlForEndpoint("http", url =>
    {
        url.DisplayText = "Swagger";
        url.Url = "/swagger";
    });

var apiEndpoint = api.GetEndpoint("http");

// The API's CORS policy only allows http://localhost:5173, so the frontend keeps that port.
builder.AddViteApp(ResourceNames.Frontend, "../../frontend")
    .WithPnpm()
    .WithReference(api).WaitFor(api)
    .WithEnvironment("VITE_API_URL", ReferenceExpression.Create($"{apiEndpoint}/api"))
    .WithEnvironment("VITE_SIGNALR_HUB_URL", ReferenceExpression.Create($"{apiEndpoint}/socket-hub"))
    .WithEndpoint("http", e => e.Port = 5173);

builder.Build().Run();
