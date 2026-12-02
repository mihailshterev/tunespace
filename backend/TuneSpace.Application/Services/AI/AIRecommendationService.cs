using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TuneSpace.Core.Common;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Application.Services.AI;

internal class AIRecommendationService(IOllamaClient ollamaClient, ILogger<AIRecommendationService> logger) : IAIRecommendationService
{
    private readonly IOllamaClient _ollamaClient = ollamaClient;
    private readonly ILogger<AIRecommendationService> _logger = logger;

    private const int MaxReasonLength = 200;

    private static readonly object ResponseSchema = new
    {
        type = "object",
        properties = new
        {
            ranking = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string" },
                        score = new { type = "number", minimum = 0, maximum = 1 },
                        reason = new { type = "string" }
                    },
                    required = new[] { "name", "score", "reason" }
                }
            },
            suggestions = new
            {
                type = "array",
                items = new
                {
                    type = "object",
                    properties = new
                    {
                        name = new { type = "string" },
                        reason = new { type = "string" }
                    },
                    required = new[] { "name", "reason" }
                }
            }
        },
        required = new[] { "ranking", "suggestions" }
    };

    async Task<AIRerankResult?> IAIRecommendationService.RerankAndExplainAsync(
        TasteProfile profile,
        IReadOnlyList<BandModel> candidates,
        int maxSuggestions,
        CancellationToken cancellationToken)
    {
        if (candidates.Count == 0)
        {
            return null;
        }

        var prompt = BuildPrompt(profile, candidates, maxSuggestions);
        using var response = await _ollamaClient.GenerateJsonAsync(prompt, ResponseSchema, cancellationToken);

        if (response is null)
        {
            return null;
        }

        try
        {
            return Parse(response.RootElement, candidates, maxSuggestions);
        }
        catch (Exception ex) when (ex is InvalidOperationException or KeyNotFoundException or FormatException)
        {
            _logger.LogWarning(ex, "Could not read the AI reranking response");
            return null;
        }
    }

    internal static string BuildPrompt(TasteProfile profile, IReadOnlyList<BandModel> candidates, int maxSuggestions)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine("You help TuneSpace, a platform for underground and local music, recommend artists to a listener.");
        prompt.AppendLine();
        prompt.AppendLine("LISTENER");

        var seeds = profile.TopSeeds(12).Select(seed => seed.Name).ToList();
        prompt.AppendLine($"- Listens to: {(seeds.Count > 0 ? string.Join(", ", seeds) : "unknown")}");

        var genres = profile.TopGenres(10);
        prompt.AppendLine($"- Favourite genres: {(genres.Count > 0 ? string.Join(", ", genres) : "unknown")}");

        if (!profile.Location.IsEmpty)
        {
            prompt.AppendLine($"- Lives in: {profile.Location}");
        }

        prompt.AppendLine($"- Wants: {DescribeAdventurousness(profile.Adventurousness)}");
        prompt.AppendLine();
        prompt.AppendLine("CANDIDATES (name | genres | origin | listeners | why it was found)");

        foreach (var candidate in candidates)
        {
            var listeners = candidate.IsRegistered
                ? "on TuneSpace"
                : candidate.Listeners > 0 ? candidate.Listeners.ToString("N0", CultureInfo.InvariantCulture) : "unknown";

            prompt.AppendLine(string.Join(" | ",
                candidate.Name,
                candidate.Genres.Count > 0 ? string.Join(", ", candidate.Genres.Take(4)) : "-",
                string.IsNullOrWhiteSpace(candidate.Location) ? "-" : candidate.Location,
                listeners,
                candidate.Reasons.Count > 0 ? string.Join("; ", candidate.Reasons.Take(2)) : string.Join(", ", candidate.Sources)));
        }

        prompt.AppendLine();
        prompt.AppendLine("TASKS");
        prompt.AppendLine("1. In \"ranking\", rate EVERY candidate from 0 to 1 for how well it fits this listener, and give one short sentence");
        prompt.AppendLine("   explaining the fit by referring to artists or genres the listener likes. Copy names exactly as written above.");
        prompt.AppendLine("   Favour bands on TuneSpace and from the listener's area when the fit is comparable.");
        if (maxSuggestions > 0)
        {
            prompt.AppendLine($"2. In \"suggestions\", name up to {maxSuggestions} real, lesser-known artists (under 100,000 monthly listeners)");
            prompt.AppendLine("   that are NOT in the candidates and NOT among the artists the listener already listens to. Only name artists");
            prompt.AppendLine("   you are sure exist. Return an empty list if you are not sure.");
        }
        else
        {
            prompt.AppendLine("2. Return an empty \"suggestions\" list.");
        }

        return prompt.ToString();
    }

    internal static AIRerankResult Parse(JsonElement root, IReadOnlyList<BandModel> candidates, int maxSuggestions)
    {
        var candidateNames = candidates
            .GroupBy(candidate => candidate.NormalizedName)
            .ToDictionary(group => group.Key, group => group.First().Name);

        var rankings = new Dictionary<string, AIRanking>(StringComparer.Ordinal);
        if (root.TryGetProperty("ranking", out var ranking) && ranking.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in ranking.EnumerateArray())
            {
                var name = MusicTextNormalizer.NormalizeArtistName(item.GetProperty("name").GetString());
                if (!candidateNames.ContainsKey(name) || rankings.ContainsKey(name))
                {
                    continue;
                }

                var score = item.GetProperty("score").ValueKind == JsonValueKind.Number ? item.GetProperty("score").GetDouble() : 0.5;
                rankings[name] = new AIRanking(Math.Clamp(score, 0, 1), Truncate(item.GetProperty("reason").GetString()));
            }
        }

        var suggestions = new List<AISuggestion>();
        if (root.TryGetProperty("suggestions", out var suggestionArray) && suggestionArray.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in suggestionArray.EnumerateArray())
            {
                var name = item.GetProperty("name").GetString()?.Trim();
                if (string.IsNullOrWhiteSpace(name) || candidateNames.ContainsKey(MusicTextNormalizer.NormalizeArtistName(name)))
                {
                    continue;
                }

                suggestions.Add(new AISuggestion(name, Truncate(item.GetProperty("reason").GetString())));
                if (suggestions.Count >= maxSuggestions)
                {
                    break;
                }
            }
        }

        return new AIRerankResult(rankings, suggestions);
    }

    private static string DescribeAdventurousness(double adventurousness)
    {
        return adventurousness switch
        {
            >= 0.75 => "to be surprised - bold, unexpected discoveries are welcome",
            >= 0.5 => "a mix of close matches and new directions",
            >= 0.25 => "mostly artists close to what they already like",
            _ => "familiar-sounding artists very close to their taste"
        };
    }

    private static string Truncate(string? text)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        return trimmed.Length > MaxReasonLength ? trimmed[..MaxReasonLength] : trimmed;
    }
}
