using System.Text.Json.Serialization;

namespace TuneSpace.Core.DTOs.Responses.LastFm;

public class LastFmSimilarArtistsResponse
{
    [JsonPropertyName("similarartists")]
    public LastFmSimilarArtists? SimilarArtists { get; set; }
}

public class LastFmSimilarArtists
{
    [JsonPropertyName("artist")]
    public List<LastFmSimilarArtist>? Artists { get; set; }
}

public class LastFmSimilarArtist
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>Similarity between 0 and 1, sent as a string.</summary>
    [JsonPropertyName("match")]
    public string? Match { get; set; }
}

/// <summary>
/// Response of <c>tag.getTopArtists</c> and <c>user.getTopArtists</c>; both use the same shape.
/// </summary>
public class LastFmTopArtistsResponse
{
    [JsonPropertyName("topartists")]
    public LastFmTopArtists? TopArtists { get; set; }
}

public class LastFmTopArtists
{
    [JsonPropertyName("artist")]
    public List<LastFmTopArtist>? Artists { get; set; }
}

public class LastFmTopArtist
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("playcount")]
    public string? PlayCount { get; set; }
}

public class LastFmUserInfoResponse
{
    [JsonPropertyName("user")]
    public LastFmUser? User { get; set; }
}

public class LastFmUser
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }
}
