using System.Text.Json.Serialization;

namespace TuneSpace.Core.DTOs.Responses.MusicBrainz;

public class MusicBrainzArtistSearchResponse
{
    [JsonPropertyName("artists")]
    public List<MusicBrainzArtist>? Artists { get; set; }
}

public class MusicBrainzArtist
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>ISO 3166-1 code, e.g. "BG".</summary>
    [JsonPropertyName("country")]
    public string? Country { get; set; }

    [JsonPropertyName("area")]
    public MusicBrainzArea? Area { get; set; }

    [JsonPropertyName("begin-area")]
    public MusicBrainzArea? BeginArea { get; set; }

    [JsonPropertyName("life-span")]
    public MusicBrainzLifeSpan? LifeSpan { get; set; }

    [JsonPropertyName("tags")]
    public List<MusicBrainzTag>? Tags { get; set; }
}

public class MusicBrainzArea
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class MusicBrainzLifeSpan
{
    [JsonPropertyName("ended")]
    public bool? Ended { get; set; }
}

public class MusicBrainzTag
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}
