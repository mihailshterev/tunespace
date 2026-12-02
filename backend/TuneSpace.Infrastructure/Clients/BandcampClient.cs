using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using TuneSpace.Core.Common;
using TuneSpace.Core.DTOs.Responses.Bandcamp;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Core.Models;

namespace TuneSpace.Infrastructure.Clients;

internal class BandcampClient(
    HttpClient httpClient,
    ILogger<BandcampClient> logger) : IBandcampClient
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly ILogger<BandcampClient> _logger = logger;

    private const string ApiUrl = "https://bandcamp.com/api/discover/1/discover_web";
    private const string ImageUrlBase = "https://f4.bcbits.com/img/";

    async Task<List<BandcampArtistModel>> IBandcampClient.DiscoverArtistsAsync(string? genre, string? countryCode, string sortBy, int limit)
    {
        var tag = string.IsNullOrWhiteSpace(genre) ? null : ToTagNormName(genre);

        // Bandcamp intersects multiple tags, so the request carries at most one.
        var requestBody = new
        {
            category_id = 0,
            tag_norm_names = tag is null ? Array.Empty<string>() : [tag],
            geoname_id = CountryCatalog.GetGeoNameId(countryCode),
            slice = sortBy,
            time_facet_id = (int?)null,
            cursor = "*",
            size = limit,
            include_result_types = new[] { "a", "s" }
        };

        var response = await CallDiscoverApi(requestBody);
        if (response is null)
        {
            return [];
        }

        // Items carry no tags any more, so the genre that was searched for is the best one available.
        var genres = MusicTextNormalizer.NormalizeGenres(genre is null ? [] : [genre]);

        var artists = response.Results
            .Select(item => ToArtistModel(item, genres))
            .Where(artist => !string.IsNullOrWhiteSpace(artist.Name))
            .DistinctBy(artist => artist.BandcampUrl.Length > 0 ? artist.BandcampUrl : artist.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (artists.Count == 0 && response.Results.Count > 0)
        {
            _logger.LogWarning("Bandcamp returned {Count} discover results but none had a band name; the response format may have changed", response.Results.Count);
        }

        return artists;
    }

    private async Task<BandcampDiscoverResponse?> CallDiscoverApi(object requestBody)
    {
        try
        {
            using var content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(ApiUrl, content);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync();
            return await JsonSerializer.DeserializeAsync<BandcampDiscoverResponse>(stream);
        }
        catch (Exception ex)
        {
            // Never throw: callers combine Bandcamp with other sources and one failure shouldn't drop them all.
            _logger.LogWarning(ex, "Error calling the Bandcamp discover API");
            return null;
        }
    }

    internal static BandcampArtistModel ToArtistModel(BandcampDiscoverItem item, List<string> genres)
    {
        return new BandcampArtistModel
        {
            Name = item.BandName?.Trim() ?? string.Empty,
            Location = string.IsNullOrWhiteSpace(item.BandLocation) ? null : item.BandLocation,
            BandcampUrl = StripQuery(item.BandUrl),
            Genres = [.. genres],
            Tags = [.. genres],
            ImageUrl = ImageUrl(item.PrimaryImage) ?? ImageUrl(item.BandImage)
        };
    }

    private static string? ImageUrl(BandcampImage? image)
    {
        if (image is null || image.ImageId <= 0)
        {
            return null;
        }

        // Release artwork ids take an "a" prefix, band photos don't. Size 10 is 1200px.
        return $"{ImageUrlBase}{(image.IsArt ? "a" : string.Empty)}{image.ImageId}_10.jpg";
    }

    /// <summary>
    /// Removes tracking parameters such as <c>?from=discover_page</c>.
    /// </summary>
    private static string StripQuery(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }

        var queryStart = url.IndexOf('?', StringComparison.Ordinal);
        return queryStart < 0 ? url : url[..queryStart];
    }

    private static string ToTagNormName(string genre)
    {
        return genre.Trim().ToLowerInvariant().Replace(' ', '-');
    }
}
