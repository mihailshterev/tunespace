using TuneSpace.Core.Common;

namespace TuneSpace.Core.Models;

/// <summary>
/// A weighted artist the user is known to like, and where that signal came from.
/// </summary>
public sealed record SeedArtist(string Name, double Weight, string Source);

/// <summary>
/// Everything the recommender knows about a user's taste, merged from Spotify, Last.fm, activity on TuneSpace
/// (followed bands, feedback) and explicit preferences. Built per request; nothing here depends on Spotify.
/// </summary>
public sealed class TasteProfile
{
    public const string SpotifySource = "Spotify";
    public const string LastFmSource = "Last.fm";
    public const string TuneSpaceSource = "TuneSpace";
    public const string PreferencesSource = "Preferences";

    public Guid UserId { get; init; }

    /// <summary>Normalized genre to weight in (0, 1]; the strongest genre has weight 1.</summary>
    public Dictionary<string, double> GenreWeights { get; } = new(StringComparer.Ordinal);

    /// <summary>Normalized artist name to seed.</summary>
    public Dictionary<string, SeedArtist> SeedArtists { get; } = new(StringComparer.Ordinal);

    /// <summary>Normalized names of artists the user already knows; they aren't recommended back.</summary>
    public HashSet<string> KnownArtistNames { get; } = new(StringComparer.Ordinal);

    /// <summary>Normalized names of artists the user rejected.</summary>
    public HashSet<string> DislikedArtistNames { get; } = new(StringComparer.Ordinal);

    public HashSet<Guid> FollowedBandIds { get; } = [];

    public HashSet<string> Sources { get; } = new(StringComparer.Ordinal);

    public ParsedLocation Location { get; set; } = ParsedLocation.Empty;

    /// <summary>0 = stay close to what I know, 1 = surprise me.</summary>
    public double Adventurousness { get; set; } = 0.5;

    public bool IsEmpty => GenreWeights.Count == 0 && SeedArtists.Count == 0;

    public void AddGenre(string? genre, double weight)
    {
        var normalized = MusicTextNormalizer.NormalizeGenre(genre);
        if (normalized is null || weight <= 0)
        {
            return;
        }

        GenreWeights[normalized] = GenreWeights.GetValueOrDefault(normalized) + weight;
    }

    public void AddSeed(string? name, double weight, string source, bool isKnown = true)
    {
        var normalized = MusicTextNormalizer.NormalizeArtistName(name);
        if (normalized.Length == 0 || weight <= 0)
        {
            return;
        }

        if (isKnown)
        {
            KnownArtistNames.Add(normalized);
        }

        SeedArtists[normalized] = SeedArtists.TryGetValue(normalized, out var existing)
            ? existing with { Weight = existing.Weight + weight }
            : new SeedArtist(name!.Trim(), weight, source);

        Sources.Add(source);
    }

    /// <summary>
    /// Scales genre and seed weights so the strongest of each is 1.
    /// </summary>
    public void Normalize()
    {
        var maxGenre = GenreWeights.Values.DefaultIfEmpty(0).Max();
        if (maxGenre > 0)
        {
            foreach (var (key, value) in GenreWeights.ToList())
            {
                GenreWeights[key] = value / maxGenre;
            }
        }

        var maxSeed = SeedArtists.Values.Select(seed => seed.Weight).DefaultIfEmpty(0).Max();
        if (maxSeed > 0)
        {
            foreach (var (key, seed) in SeedArtists.ToList())
            {
                SeedArtists[key] = seed with { Weight = seed.Weight / maxSeed };
            }
        }
    }

    public List<string> TopGenres(int count)
    {
        return [.. GenreWeights.OrderByDescending(kvp => kvp.Value).Take(count).Select(kvp => kvp.Key)];
    }

    public List<SeedArtist> TopSeeds(int count)
    {
        return [.. SeedArtists.Values.OrderByDescending(seed => seed.Weight).Take(count)];
    }
}
