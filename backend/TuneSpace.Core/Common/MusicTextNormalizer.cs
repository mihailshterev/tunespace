using System.Text;
using System.Text.RegularExpressions;

namespace TuneSpace.Core.Common;

/// <summary>
/// Normalizes artist names and genre tags so data from Spotify, Last.fm, MusicBrainz, Bandcamp and band profiles
/// can be compared ("Hip-Hop", "hiphop" and "hip hop" are the same genre; "The Cure" and "cure" the same artist).
/// </summary>
public static partial class MusicTextNormalizer
{
    private static readonly Dictionary<string, string> GenreAliases = new(StringComparer.Ordinal)
    {
        ["hiphop"] = "hip hop",
        ["hip-hop"] = "hip hop",
        ["rap"] = "hip hop",
        ["rnb"] = "r&b",
        ["r and b"] = "r&b",
        ["rhythm and blues"] = "r&b",
        ["dnb"] = "drum and bass",
        ["drum n bass"] = "drum and bass",
        ["drum & bass"] = "drum and bass",
        ["synth pop"] = "synthpop",
        ["post rock"] = "post-rock",
        ["post punk"] = "post-punk",
        ["post metal"] = "post-metal",
        ["shoegazing"] = "shoegaze",
        ["electronica"] = "electronic",
        ["electro"] = "electronic",
        ["alt rock"] = "alternative rock",
        ["alternative"] = "alternative rock",
        ["prog rock"] = "progressive rock",
        ["prog metal"] = "progressive metal",
        ["lofi"] = "lo-fi",
        ["lo fi"] = "lo-fi",
    };

    /// <summary>
    /// Last.fm tags that describe the listener rather than the music.
    /// </summary>
    private static readonly HashSet<string> NonGenreTags = new(StringComparer.Ordinal)
    {
        "seen live", "favorites", "favourites", "favorite", "favourite", "albums i own", "my favorites",
        "awesome", "love", "beautiful", "cool", "amazing", "spotify", "under 2000 listeners", "all", "music",
        "male vocalists", "female vocalists", "check out", "good", "best", "fun",
    };

    public static string NormalizeArtistName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var normalized = WhitespaceRegex().Replace(name.Trim().ToLowerInvariant(), " ");
        return normalized.StartsWith("the ", StringComparison.Ordinal) && normalized.Length > 4 ? normalized[4..] : normalized;
    }

    /// <summary>
    /// Returns the canonical form of a genre, or null for tags that aren't genres (e.g. "seen live", "2010s").
    /// </summary>
    public static string? NormalizeGenre(string? genre)
    {
        if (string.IsNullOrWhiteSpace(genre))
        {
            return null;
        }

        var normalized = WhitespaceRegex().Replace(genre.Trim().ToLowerInvariant().Replace('_', ' '), " ");

        if (NonGenreTags.Contains(normalized) || DecadeRegex().IsMatch(normalized) || normalized.Length > 40)
        {
            return null;
        }

        return GenreAliases.TryGetValue(normalized, out var alias) ? alias : normalized;
    }

    public static List<string> NormalizeGenres(IEnumerable<string>? genres)
    {
        if (genres is null)
        {
            return [];
        }

        return [.. genres
            .Select(NormalizeGenre)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal)];
    }

    /// <summary>
    /// 1 for the same genre, 0.5 when one is a more specific form of the other ("rock" and "indie rock"), else 0.
    /// </summary>
    public static double GenreSimilarity(string normalizedA, string normalizedB)
    {
        if (string.Equals(normalizedA, normalizedB, StringComparison.Ordinal))
        {
            return 1.0;
        }

        var tokensA = Tokenize(normalizedA);
        var tokensB = Tokenize(normalizedB);

        return tokensA.IsSubsetOf(tokensB) || tokensB.IsSubsetOf(tokensA) ? 0.5 : 0.0;
    }

    /// <summary>
    /// Removes diacritics so "Motörhead" and "Motorhead" compare equal.
    /// </summary>
    public static string RemoveDiacritics(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (var character in decomposed)
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) != System.Globalization.UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static HashSet<string> Tokenize(string genre)
    {
        return [.. genre.Split([' ', '-', '/'], StringSplitOptions.RemoveEmptyEntries)];
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"^(\d{2}|\d{4})s$")]
    private static partial Regex DecadeRegex();
}
