using System.Text.Json.Serialization;
using TuneSpace.Core.Common;

namespace TuneSpace.Core.Models;

public class BandModel
{
    public string? Id { get; set; } = null;
    public string Name { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public List<string> Genres { get; set; } = [];
    public int Listeners { get; set; }
    public int PlayCount { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string ExternalUrl { get; set; } = string.Empty;
    public byte[] CoverImage { get; set; } = [];
    public double? Popularity { get; set; }
    public double RelevanceScore { get; set; }
    public double DiversityScore { get; set; }
    public List<string> SimilarArtists { get; set; } = [];
    public bool IsRegistered { get; set; } = false;

    [JsonIgnore]
    public string? SimilarToArtistName { get; set; }

    [JsonIgnore]
    public string? SimilarToRegisteredBand { get; set; }

    [JsonIgnore]
    public bool IsLesserKnown => Listeners < 100000 || Popularity < 40;

    public bool IsFromSearch { get; set; }
    public bool IsNewRelease { get; set; }
    public List<string> SearchTags { get; set; } = [];

    public string? LatestAlbum { get; set; }
    public string? LatestAlbumReleaseDate { get; set; }

    public Dictionary<string, string> ExternalUrls { get; set; } = [];
    public string? Description { get; set; }
    public int Followers { get; set; }

    /// <summary>Every source that suggested this artist, e.g. "Similar artists" and "Local scene".</summary>
    public List<string> Sources { get; set; } = [];

    /// <summary>Human-readable reasons, e.g. "Similar to Deftones" or "From Sofia".</summary>
    public List<string> Reasons { get; set; } = [];

    /// <summary>When the band joined TuneSpace (registered bands only).</summary>
    public DateTime? RegisteredAt { get; set; }

    public DateTime? NextEventDate { get; set; }
    public string? NextEventLocation { get; set; }

    /// <summary>Last.fm similarity (0-1) to the seed artist in <see cref="SimilarToArtistName"/>.</summary>
    [JsonIgnore]
    public double SimilarityMatch { get; set; }

    /// <summary>How strongly fans of the user's bands also follow this band (0-1).</summary>
    [JsonIgnore]
    public double FanOverlapScore { get; set; }

    [JsonIgnore]
    public double? VectorSimilarity { get; set; }

    /// <summary>How confident the AI reranker is in this recommendation (0-1), when it ran.</summary>
    public double? AIConfidence { get; set; }

    [JsonIgnore]
    public Dictionary<string, double> ScoringFactors { get; set; } = [];

    [JsonIgnore]
    public string NormalizedName => MusicTextNormalizer.NormalizeArtistName(Name);

    public void AddSource(string source)
    {
        if (!Sources.Contains(source))
        {
            Sources.Add(source);
        }
    }

    public void AddReason(string? reason)
    {
        if (!string.IsNullOrWhiteSpace(reason) && !Reasons.Contains(reason, StringComparer.OrdinalIgnoreCase))
        {
            Reasons.Add(reason);
        }
    }
}
