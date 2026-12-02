using System.Text.Json.Serialization;

namespace TuneSpace.Core.DTOs.Responses.Bandcamp;

/// <summary>
/// Response of Bandcamp's (unofficial) discover API, <c>POST https://bandcamp.com/api/discover/1/discover_web</c>.
/// Only the fields TuneSpace uses are mapped. The API uses camelCase; items carry no tags, only the top-level
/// <c>bandGenreId</c>, so the genre has to come from the request.
/// </summary>
public class BandcampDiscoverResponse
{
    [JsonPropertyName("results")]
    public List<BandcampDiscoverItem> Results { get; set; } = [];

    [JsonPropertyName("resultCount")]
    public int ResultCount { get; set; }

    [JsonPropertyName("cursor")]
    public string? Cursor { get; set; }
}

public class BandcampDiscoverItem
{
    [JsonPropertyName("itemId")]
    public long ItemId { get; set; }

    /// <summary>"a" for albums, "t" for tracks.</summary>
    [JsonPropertyName("itemType")]
    public string? ItemType { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("itemUrl")]
    public string? ItemUrl { get; set; }

    [JsonPropertyName("primaryImage")]
    public BandcampImage? PrimaryImage { get; set; }

    [JsonPropertyName("bandImage")]
    public BandcampImage? BandImage { get; set; }

    [JsonPropertyName("bandId")]
    public long BandId { get; set; }

    [JsonPropertyName("albumArtist")]
    public string? AlbumArtist { get; set; }

    [JsonPropertyName("bandName")]
    public string? BandName { get; set; }

    [JsonPropertyName("bandUrl")]
    public string? BandUrl { get; set; }

    /// <summary>Free text such as "Sofia, Bulgaria" or "Bulgaria"; often empty.</summary>
    [JsonPropertyName("bandLocation")]
    public string? BandLocation { get; set; }

    [JsonPropertyName("bandGenreId")]
    public int? BandGenreId { get; set; }

    [JsonPropertyName("releaseDate")]
    public string? ReleaseDate { get; set; }
}

public class BandcampImage
{
    [JsonPropertyName("imageId")]
    public long ImageId { get; set; }

    /// <summary>True for release artwork ("a" prefix in image URLs), false for band photos.</summary>
    [JsonPropertyName("isArt")]
    public bool IsArt { get; set; }
}
