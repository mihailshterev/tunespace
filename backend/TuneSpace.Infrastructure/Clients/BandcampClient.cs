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

    async Task<List<BandcampArtistModel>> IBandcampClient.DiscoverArtistsAsync(string? genre, string? countryCode, string sortBy, int limit)
    {
        var tag = string.IsNullOrWhiteSpace(genre) ? null : NormalizeGenre(genre);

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

        return await CallDiscoverApi(requestBody);
    }

    private async Task<List<BandcampArtistModel>> CallDiscoverApi(object requestBody)
    {
        var artists = new List<BandcampArtistModel>();

        try
        {
            var json = JsonSerializer.Serialize(requestBody);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(ApiUrl, content);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync();
            var discoverResponse = JsonSerializer.Deserialize<BandcampDiscoverResponse>(responseContent);

            if (discoverResponse?.Results != null)
            {
                foreach (var item in discoverResponse.Results)
                {
                    var artist = ConvertToArtistModel(item);
                    if (!string.IsNullOrEmpty(artist.Name))
                    {
                        artists.Add(artist);
                    }
                }
            }
        }
        catch (Exception)
        {
            _logger.LogError("Error calling Bandcamp Discover API");
        }

        return artists;
    }

    private static BandcampArtistModel ConvertToArtistModel(BandcampDiscoverItem item)
    {
        var artist = new BandcampArtistModel
        {
            Name = item.BandName,
            Location = item.BandLocation,
            Description = null,
            BandcampUrl = item.BandUrl,
            Genres = MusicTextNormalizer.NormalizeGenres(item.ItemTags?.Select(t => t.Name)),
            Tags = item.ItemTags?.Select(t => t.Name).ToList() ?? [],
        };

        if (item.ItemImageId.HasValue)
        {
            artist.ImageUrl = $"https://f4.bcbits.com/img/a{item.ItemImageId}_10.jpg";
        }
        else if (item.BandLatestArtId.HasValue)
        {
            artist.ImageUrl = $"https://f4.bcbits.com/img/a{item.BandLatestArtId}_10.jpg";
        }

        return artist;
    }

    private static string NormalizeGenre(string genre)
    {
        return genre.ToLowerInvariant().Replace(" ", "-");
    }
}
