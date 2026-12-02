using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TuneSpace.Core.DTOs.Responses.LastFm;
using TuneSpace.Core.Exceptions;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Core.Interfaces.IInfrastructure;
using TuneSpace.Core.Models;
using TuneSpace.Infrastructure.Options;

namespace TuneSpace.Infrastructure.Clients;

internal class LastFmClient(
    HttpClient httpClient,
    IOptions<LastFmOptions> lastFmOptions,
    IBandCachingService cachingService,
    ILogger<LastFmClient> logger) : ILastFmClient
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly LastFmOptions _lastFmOptions = lastFmOptions.Value;
    private readonly IBandCachingService _cachingService = cachingService;
    private readonly ILogger<LastFmClient> _logger = logger;

    private const string BaseUrl = "https://ws.audioscrobbler.com/2.0/";

    bool ILastFmClient.IsEnabled => _lastFmOptions.Enabled;

    async Task<BandModel> ILastFmClient.GetBandDataAsync(string bandName)
    {
        var cacheKey = $"lastfm_band_{bandName.ToLowerInvariant()}";

        return await _cachingService.GetOrCreateCachedItemAsync(
            cacheKey,
            async () =>
            {
                var bandData = await GetAsync<LastFmArtistInfoResponse>("artist.getInfo", ("artist", bandName), ("autocorrect", "1"));
                var artist = bandData?.Artist;

                if (artist is null)
                {
                    return new BandModel { Name = bandName };
                }

                return new BandModel
                {
                    Name = artist.Name ?? bandName,
                    Listeners = int.TryParse(artist.Stats?.Listeners, out var listeners) ? listeners : 0,
                    PlayCount = int.TryParse(artist.Stats?.PlayCount, out var playCount) ? playCount : 0,
                    ExternalUrl = artist.Url ?? string.Empty,
                    Genres = artist.Tags?.Tag?
                        .Select(tag => tag.Name ?? string.Empty)
                        .Where(tag => tag.Length > 0)
                        .ToList() ?? []
                };
            },
            TimeSpan.FromHours(24));
    }

    async Task<List<SimilarArtistMatch>> ILastFmClient.GetSimilarArtistsAsync(string bandName, int limit)
    {
        var cacheKey = $"lastfm_similar_{bandName.ToLowerInvariant()}_{limit}";

        return await _cachingService.GetOrCreateCachedItemAsync(
            cacheKey,
            async () =>
            {
                var response = await GetAsync<LastFmSimilarArtistsResponse>(
                    "artist.getSimilar", ("artist", bandName), ("limit", limit.ToString(CultureInfo.InvariantCulture)), ("autocorrect", "1"));

                return response?.SimilarArtists?.Artists?
                    .Where(artist => !string.IsNullOrWhiteSpace(artist.Name))
                    .Select(artist => new SimilarArtistMatch(
                        artist.Name!,
                        double.TryParse(artist.Match, NumberStyles.Float, CultureInfo.InvariantCulture, out var match) ? Math.Clamp(match, 0, 1) : 0))
                    .ToList() ?? [];
            },
            TimeSpan.FromHours(24));
    }

    async Task<List<string>> ILastFmClient.GetTopArtistsByTagAsync(string tag, int page, int limit)
    {
        var cacheKey = $"lastfm_tag_{tag.ToLowerInvariant()}_{page}_{limit}";

        return await _cachingService.GetOrCreateCachedItemAsync(
            cacheKey,
            async () =>
            {
                var response = await GetAsync<LastFmTopArtistsResponse>(
                    "tag.getTopArtists",
                    ("tag", tag),
                    ("page", page.ToString(CultureInfo.InvariantCulture)),
                    ("limit", limit.ToString(CultureInfo.InvariantCulture)));

                return response?.TopArtists?.Artists?
                    .Select(artist => artist.Name ?? string.Empty)
                    .Where(name => name.Length > 0)
                    .ToList() ?? [];
            },
            TimeSpan.FromHours(24));
    }

    async Task<List<LastFmUserArtist>> ILastFmClient.GetUserTopArtistsAsync(string username, string period, int limit)
    {
        var cacheKey = $"lastfm_user_top_{username.ToLowerInvariant()}_{period}_{limit}";

        return await _cachingService.GetOrCreateCachedItemAsync(
            cacheKey,
            async () =>
            {
                var response = await GetAsync<LastFmTopArtistsResponse>(
                    "user.getTopArtists",
                    ("user", username),
                    ("period", period),
                    ("limit", limit.ToString(CultureInfo.InvariantCulture)));

                return response?.TopArtists?.Artists?
                    .Where(artist => !string.IsNullOrWhiteSpace(artist.Name))
                    .Select(artist => new LastFmUserArtist(artist.Name!, int.TryParse(artist.PlayCount, out var plays) ? plays : 0))
                    .ToList() ?? [];
            },
            TimeSpan.FromHours(6));
    }

    async Task<string?> ILastFmClient.GetUsernameAsync(string username)
    {
        var response = await GetAsync<LastFmUserInfoResponse>("user.getInfo", ("user", username));
        return response?.User?.Name;
    }

    /// <summary>
    /// Calls a Last.fm method with URL-encoded parameters. Returns null when Last.fm reports an error
    /// (unknown artist, user or tag) instead of throwing, so one bad name doesn't fail a whole batch.
    /// </summary>
    private async Task<T?> GetAsync<T>(string method, params (string Key, string Value)[] parameters) where T : class
    {
        if (DateTime.UtcNow.Ticks < Interlocked.Read(ref _pausedUntilTicks))
        {
            throw new LastFmUnavailableException(_pauseReason);
        }

        var query = string.Join("&", parameters.Select(p => $"{p.Key}={Uri.EscapeDataString(p.Value)}"));
        var url = $"{BaseUrl}?method={method}&{query}&api_key={_lastFmOptions.ApiKey}&format=json";

        using var response = await _httpClient.GetAsync(url);

        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            return null;
        }

        var content = await response.Content.ReadAsStringAsync();

        if (response.StatusCode == HttpStatusCode.Forbidden && TryGetKeyRejection(content, out var reason))
        {
            Pause(reason);
            throw new LastFmUnavailableException(reason);
        }

        response.EnsureSuccessStatusCode();

        try
        {
            using var document = JsonDocument.Parse(content);
            if (document.RootElement.TryGetProperty("error", out _))
            {
                return null;
            }

            return document.RootElement.Deserialize<T>();
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Unexpected Last.fm response for {Method}", method);
            return null;
        }
    }

    /// <summary>
    /// Error codes meaning the API key itself is refused: 10 invalid key, 26 suspended key, 33 the key owner needs
    /// Last.fm Pro (required for all read methods since 1 December 2026). Retrying can't fix these.
    /// </summary>
    private static readonly HashSet<int> KeyRejectionCodes = [10, 26, 33];

    private static readonly TimeSpan PauseDuration = TimeSpan.FromHours(1);
    private static long _pausedUntilTicks;
    private static string _pauseReason = string.Empty;

    private static bool TryGetKeyRejection(string content, out string reason)
    {
        reason = string.Empty;

        try
        {
            using var document = JsonDocument.Parse(content);
            if (document.RootElement.TryGetProperty("error", out var error)
                && error.ValueKind == JsonValueKind.Number
                && KeyRejectionCodes.Contains(error.GetInt32()))
            {
                reason = document.RootElement.TryGetProperty("message", out var message)
                    ? message.GetString() ?? "Last.fm rejected the API key."
                    : "Last.fm rejected the API key.";
                return true;
            }
        }
        catch (JsonException)
        {
        }

        return false;
    }

    /// <summary>
    /// Stops calling Last.fm for a while, so each recommendation request doesn't fire dozens of calls that will fail.
    /// </summary>
    private void Pause(string reason)
    {
        _pauseReason = reason;
        var until = (DateTime.UtcNow + PauseDuration).Ticks;
        if (Interlocked.Exchange(ref _pausedUntilTicks, until) < DateTime.UtcNow.Ticks)
        {
            _logger.LogWarning("Last.fm rejected the API key ({Reason}). Last.fm features are paused for {Duration}.", reason, PauseDuration);
        }
    }
}
