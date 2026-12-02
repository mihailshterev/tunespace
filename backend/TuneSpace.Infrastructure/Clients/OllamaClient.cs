using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Infrastructure.Options;

namespace TuneSpace.Infrastructure.Clients;

internal class OllamaClient(HttpClient httpClient, IOptions<OllamaOptions> options, ILogger<OllamaClient> logger) : IOllamaClient
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly OllamaOptions _options = options.Value;
    private readonly ILogger<OllamaClient> _logger = logger;

    private const string GenerateEndpoint = "api/generate";
    private const string EmbedEndpoint = "api/embed";

    string IOllamaClient.EmbeddingModel => _options.EmbeddingModel;

    async Task<JsonDocument?> IOllamaClient.GenerateJsonAsync(string prompt, object jsonSchema, CancellationToken cancellationToken)
    {
        var request = new
        {
            model = _options.Model,
            prompt,
            stream = false,
            format = jsonSchema,
            options = new { temperature = 0.3 }
        };

        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(_options.GenerateTimeoutSeconds));

            using var response = await _httpClient.PostAsJsonAsync(GenerateEndpoint, request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Ollama generate returned {StatusCode} for model {Model}", response.StatusCode, _options.Model);
                return null;
            }

            var body = await response.Content.ReadFromJsonAsync<GenerateResponse>(timeout.Token);
            return string.IsNullOrWhiteSpace(body?.Response) ? null : JsonDocument.Parse(body.Response);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Ollama generation with model {Model} failed", _options.Model);
            return null;
        }
    }

    async Task<IReadOnlyList<float[]>?> IOllamaClient.EmbedAsync(IReadOnlyList<string> inputs, CancellationToken cancellationToken)
    {
        if (inputs.Count == 0)
        {
            return [];
        }

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                EmbedEndpoint,
                new { model = _options.EmbeddingModel, input = inputs, truncate = true },
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Ollama embed returned {StatusCode} for model {Model}", response.StatusCode, _options.EmbeddingModel);
                return null;
            }

            var body = await response.Content.ReadFromJsonAsync<EmbedResponse>(cancellationToken);
            return body?.Embeddings is { } embeddings && embeddings.Count == inputs.Count ? embeddings : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "Ollama embedding with model {Model} failed", _options.EmbeddingModel);
            return null;
        }
    }

    private sealed class GenerateResponse
    {
        [JsonPropertyName("response")]
        public string? Response { get; set; }
    }

    private sealed class EmbedResponse
    {
        [JsonPropertyName("embeddings")]
        public List<float[]>? Embeddings { get; set; }
    }
}
