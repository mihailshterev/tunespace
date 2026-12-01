using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Infrastructure.Options;

namespace TuneSpace.Infrastructure.Clients;

internal class OllamaClient(HttpClient httpClient, IOptions<OllamaOptions> options) : IOllamaClient
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly string _modelName = options.Value.Model;

    private const string GenerateEndpoint = "api/generate";

    async Task<string> IOllamaClient.Prompt(string location, List<string> genres)
    {
        var requestData = new
        {
            model = _modelName,
            prompt = $"The user is from {location} and prefers these genres {string.Join(",", genres)}. Suggest underground and lesser known bands from their location that match their taste. (give them in a list without descriptions) and don't say anything else",
            stream = false
        };

        string json = JsonSerializer.Serialize(requestData);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(GenerateEndpoint, content);
        response.EnsureSuccessStatusCode();

        string result = await response.Content.ReadAsStringAsync();
        return result;
    }

    async Task<string> IOllamaClient.PromptWithContext(string enhancedPrompt)
    {
        var requestData = new
        {
            model = _modelName,
            prompt = enhancedPrompt,
            stream = false
        };

        string json = JsonSerializer.Serialize(requestData);
        using var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync(GenerateEndpoint, content);
        response.EnsureSuccessStatusCode();

        string result = await response.Content.ReadAsStringAsync();
        return result;
    }
}
