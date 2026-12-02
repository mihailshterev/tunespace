using System.Text.Json.Serialization;

namespace TuneSpace.Core.DTOs.Responses.Spotify;

public class SpotifyTopArtistResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("genres")]
    public List<string> Genres { get; set; } = [];

    [JsonPropertyName("popularity")]
    public int? Popularity { get; set; }

    [JsonPropertyName("followers")]
    public Followers? Followers { get; set; }

    [JsonPropertyName("images")]
    public List<SpotifyImageDTO> Images { get; set; } = [];
}
