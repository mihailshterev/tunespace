using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TuneSpace.Core.Common;
using TuneSpace.Core.DTOs.Responses.MusicBrainz;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Core.Models;

namespace TuneSpace.Infrastructure.Clients;

internal class MusicBrainzClient : IMusicBrainzClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<MusicBrainzClient> _logger;
    private const string BaseUrl = "https://musicbrainz.org/ws/2";

    /// <summary>MusicBrainz allows one request per second per client.</summary>
    private static readonly TimeSpan RateLimitDelay = TimeSpan.FromMilliseconds(1100);

    public MusicBrainzClient(HttpClient httpClient, ILogger<MusicBrainzClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _httpClient.DefaultRequestHeaders.Add("User-Agent", "TuneSpace/1.0 (https://github.com/tunespace)");
        _httpClient.DefaultRequestHeaders.Add("Accept", "application/json");
    }

    async Task<List<BandModel>> IMusicBrainzClient.GetActiveArtistsByLocationAsync(ParsedLocation location, IReadOnlyList<string> genres, int limit)
    {
        if (location.IsEmpty)
        {
            return [];
        }

        var genreClause = genres.Count > 0
            ? " AND (" + string.Join(" OR ", genres.Take(5).Select(genre => $"tag:\"{Escape(genre)}\"")) + ")"
            : string.Empty;
        var countryClause = location.CountryCode is not null ? $" AND country:{location.CountryCode}" : string.Empty;

        var results = new List<BandModel>();

        if (location.City is not null)
        {
            var city = Escape(location.City);
            results.AddRange(await SearchAsync($"(area:\"{city}\" OR beginarea:\"{city}\"){countryClause}{genreClause}", limit));
        }

        if (results.Count < limit / 2 && location.CountryCode is not null)
        {
            if (results.Count > 0)
            {
                await Task.Delay(RateLimitDelay);
            }

            var countryResults = await SearchAsync($"country:{location.CountryCode}{genreClause}", limit - results.Count);
            var knownIds = results.Select(band => band.Id).ToHashSet();
            results.AddRange(countryResults.Where(band => !knownIds.Contains(band.Id)));
        }

        return results;
    }

    private async Task<List<BandModel>> SearchAsync(string query, int limit)
    {
        var url = $"{BaseUrl}/artist/?query={Uri.EscapeDataString(query + " AND ended:false")}&limit={limit.ToString(CultureInfo.InvariantCulture)}&fmt=json";

        try
        {
            using var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("MusicBrainz search returned {StatusCode}", response.StatusCode);
                return [];
            }

            var data = JsonSerializer.Deserialize<MusicBrainzArtistSearchResponse>(await response.Content.ReadAsStringAsync());

            return data?.Artists?
                .Where(artist => !string.IsNullOrWhiteSpace(artist.Name) && artist.LifeSpan?.Ended != true)
                .Select(ToBandModel)
                .ToList() ?? [];
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _logger.LogWarning(ex, "MusicBrainz search failed");
            return [];
        }
    }

    private static BandModel ToBandModel(MusicBrainzArtist artist)
    {
        var country = CountryCatalog.TryResolve(artist.Country, out var countryName, out _) ? countryName : artist.Country;
        var area = artist.BeginArea?.Name ?? artist.Area?.Name;
        var city = string.Equals(area, countryName, StringComparison.OrdinalIgnoreCase) ? null : area;
        var url = artist.Id is not null ? $"https://musicbrainz.org/artist/{artist.Id}" : string.Empty;

        return new BandModel
        {
            Id = artist.Id,
            Name = artist.Name!,
            Location = ParsedLocation.FromParts(city, country).ToString(),
            Genres = MusicTextNormalizer.NormalizeGenres(artist.Tags?.Select(tag => tag.Name ?? string.Empty)),
            ExternalUrl = url,
            ExternalUrls = url.Length > 0 ? new Dictionary<string, string> { ["musicbrainz"] = url } : []
        };
    }

    /// <summary>
    /// Removes characters that would break out of a quoted Lucene term.
    /// </summary>
    private static string Escape(string value)
    {
        return value.Replace("\\", string.Empty, StringComparison.Ordinal).Replace("\"", string.Empty, StringComparison.Ordinal);
    }
}
