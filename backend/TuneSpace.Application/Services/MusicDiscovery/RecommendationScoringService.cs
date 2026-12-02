using TuneSpace.Core.Common;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class RecommendationScoringService : IRecommendationScoringService
{
    private static readonly TimeSpan CooldownPeriod = TimeSpan.FromDays(7);
    private const double MinRegisteredScoreRatio = 0.35;
    private const double JitterAmplitude = 0.03;

    void IRecommendationScoringService.Score(
        IReadOnlyList<BandModel> candidates,
        TasteProfile profile,
        IReadOnlyDictionary<string, double>? learnedWeights,
        IReadOnlyDictionary<string, DateTime> recentlyRecommended)
    {
        var includeAI = candidates.Any(candidate => candidate.AIConfidence.HasValue);
        var weights = BuildWeights(learnedWeights, profile.Adventurousness, includeAI);
        var totalWeight = weights.Values.Sum();
        var now = DateTime.UtcNow;

        foreach (var candidate in candidates)
        {
            var factors = ComputeFactors(candidate, profile, includeAI, now);
            candidate.ScoringFactors = factors;

            var score = factors.Sum(factor => factor.Value * weights.GetValueOrDefault(factor.Key)) / totalWeight;

            if (recentlyRecommended.TryGetValue(candidate.NormalizedName, out var lastShown))
            {
                var elapsed = Math.Clamp((now - lastShown) / CooldownPeriod, 0, 1);
                // A gentle damping: scores sit in a narrow range, so a stronger one would push the best matches
                // below weak ones for days after they were shown.
                score *= 0.8 + (0.2 * elapsed);
            }

            // A little noise so equally good candidates rotate between visits.
            score += Random.Shared.NextDouble() * JitterAmplitude * (0.5 + profile.Adventurousness);

            candidate.RelevanceScore = Math.Clamp(score, 0, 1);
        }
    }

    List<BandModel> IRecommendationScoringService.SelectDiverse(IReadOnlyList<BandModel> candidates, int count, double diversity, double minRegisteredShare)
    {
        var lambda = 1.0 - Math.Clamp(diversity, 0, 1);
        var pool = candidates.OrderByDescending(c => c.RelevanceScore).ToList();
        var selected = new List<BandModel>();

        if (pool.Count == 0 || count <= 0)
        {
            return selected;
        }

        var genreSets = new Dictionary<BandModel, HashSet<string>>(ReferenceEqualityComparer.Instance);
        // Highest similarity of each remaining candidate to anything selected so far, updated after every pick.
        var redundancy = new Dictionary<BandModel, double>(ReferenceEqualityComparer.Instance);
        foreach (var candidate in pool)
        {
            genreSets[candidate] = MusicTextNormalizer.NormalizeGenres(candidate.Genres).ToHashSet();
            redundancy[candidate] = 0;
        }

        // Only registered bands that are reasonably relevant count towards the quota.
        var registeredFloor = pool[0].RelevanceScore * MinRegisteredScoreRatio;
        var registeredTarget = (int)Math.Ceiling(count * minRegisteredShare);
        var selectedRegistered = 0;

        while (selected.Count < count && pool.Count > 0)
        {
            // Spread evenly: the first slot always goes to the best match, then registered bands fall due at
            // regular intervals so the quota is met by the end of the list.
            var registeredDue = selectedRegistered < registeredTarget
                && selectedRegistered < (double)registeredTarget * selected.Count / count;

            var eligible = registeredDue
                ? pool.Where(c => c.IsRegistered && c.RelevanceScore >= registeredFloor).ToList()
                : pool;

            if (eligible.Count == 0)
            {
                eligible = pool;
                registeredTarget = selectedRegistered;
            }

            BandModel? best = null;
            var bestValue = double.MinValue;

            foreach (var candidate in eligible)
            {
                var value = (lambda * candidate.RelevanceScore) - ((1 - lambda) * redundancy[candidate]);

                if (value > bestValue)
                {
                    bestValue = value;
                    best = candidate;
                }
            }

            best!.DiversityScore = Math.Clamp(bestValue, 0, 1);
            selected.Add(best);
            pool.Remove(best);

            if (best.IsRegistered)
            {
                selectedRegistered++;
            }

            foreach (var candidate in pool)
            {
                var similarity = Similarity(candidate, best, genreSets[candidate], genreSets[best]);
                if (similarity > redundancy[candidate])
                {
                    redundancy[candidate] = similarity;
                }
            }
        }

        return selected;
    }

    internal static Dictionary<string, double> ComputeFactors(BandModel candidate, TasteProfile profile, bool includeAI, DateTime now)
    {
        var factors = new Dictionary<string, double>
        {
            [RecommendationFactors.GenreMatch] = GenreMatch(candidate.Genres, profile.GenreWeights),
            [RecommendationFactors.SimilarArtist] = Math.Clamp(candidate.SimilarityMatch, 0, 1),
            [RecommendationFactors.LocationMatch] = LocationScore(ParsedLocation.Parse(candidate.Location), profile.Location),
            [RecommendationFactors.Obscurity] = Obscurity(candidate),
            [RecommendationFactors.RegisteredBand] = candidate.IsRegistered ? TasteFit(candidate, profile) : 0,
            [RecommendationFactors.NewOnPlatform] = NewOnPlatform(candidate.RegisteredAt, now),
            [RecommendationFactors.UpcomingNearby] = UpcomingNearby(candidate, profile.Location, now),
            [RecommendationFactors.FanOverlap] = Math.Clamp(candidate.FanOverlapScore, 0, 1),
            [RecommendationFactors.VectorSimilarity] = candidate.VectorSimilarity is { } similarity ? Math.Clamp((similarity - 0.3) / 0.5, 0, 1) : 0,
            [RecommendationFactors.NewRelease] = candidate.IsNewRelease ? 1 : 0,
            [RecommendationFactors.SourceAgreement] = Math.Clamp((candidate.Sources.Count - 1) / 2.0, 0, 1),
        };

        if (includeAI)
        {
            factors[RecommendationFactors.AIConfidence] = candidate.AIConfidence ?? 0.3;
        }

        return factors;
    }

    internal static Dictionary<string, double> BuildWeights(IReadOnlyDictionary<string, double>? learnedWeights, double adventurousness, bool includeAI)
    {
        var weights = RecommendationFactors.DefaultWeights.Keys
            .Where(factor => includeAI || factor != RecommendationFactors.AIConfidence)
            .ToDictionary(factor => factor, factor => RecommendationFactors.GetWeight(learnedWeights, factor));

        // Adventurous users care more about obscurity and less about staying close to their known taste.
        var familiarity = 1.25 - (0.5 * adventurousness);
        weights[RecommendationFactors.Obscurity] *= 0.5 + adventurousness;
        weights[RecommendationFactors.GenreMatch] *= familiarity;
        weights[RecommendationFactors.SimilarArtist] *= familiarity;
        weights[RecommendationFactors.VectorSimilarity] *= familiarity;

        return weights;
    }

    /// <summary>
    /// For each of the band's genres, the best weighted match among the user's genres; the top three are averaged so
    /// bands with many tags aren't penalised.
    /// </summary>
    internal static double GenreMatch(IReadOnlyList<string> bandGenres, IReadOnlyDictionary<string, double> profileGenres)
    {
        if (bandGenres.Count == 0 || profileGenres.Count == 0)
        {
            return 0;
        }

        var best = MusicTextNormalizer.NormalizeGenres(bandGenres)
            .Select(genre => profileGenres.Max(p => MusicTextNormalizer.GenreSimilarity(genre, p.Key) * p.Value))
            .OrderByDescending(score => score)
            .Take(3)
            .ToList();

        return best.Count == 0 ? 0 : Math.Clamp(best.Average(), 0, 1);
    }

    /// <summary>
    /// How well a band matches the listener's taste, from the strongest of genre, fan overlap and sound. The TuneSpace
    /// boost is scaled by this, so registered bands are favoured when they fit rather than for merely being registered.
    /// </summary>
    internal static double TasteFit(BandModel candidate, TasteProfile profile)
    {
        var vector = candidate.VectorSimilarity is { } similarity ? Math.Clamp((similarity - 0.3) / 0.5, 0, 1) : 0;
        return Math.Max(GenreMatch(candidate.Genres, profile.GenreWeights), Math.Max(Math.Clamp(candidate.FanOverlapScore, 0, 1), vector));
    }

    internal static double LocationScore(ParsedLocation candidate, ParsedLocation user)
    {
        return candidate.MatchAgainst(user) switch
        {
            LocationMatch.City => 1.0,
            LocationMatch.Country => 0.6,
            _ => 0.0
        };
    }

    /// <summary>
    /// 1 for unknown-to-the-world artists, falling with the log of Last.fm listeners (1k ≈ 0.5, 1M ≈ 0).
    /// Registered bands count as fully underground; artists Last.fm doesn't know score 0.7.
    /// </summary>
    internal static double Obscurity(BandModel candidate)
    {
        if (candidate.IsRegistered)
        {
            return 1.0;
        }

        return candidate.Listeners <= 0 ? 0.7 : Math.Clamp(1.0 - (Math.Log10(candidate.Listeners) / 6.0), 0, 1);
    }

    internal static double NewOnPlatform(DateTime? registeredAt, DateTime now)
    {
        if (registeredAt is null)
        {
            return 0;
        }

        var days = (now - registeredAt.Value).TotalDays;
        return days is < 0 or > 30 ? 0 : 1.0 - (days / 30.0);
    }

    internal static double UpcomingNearby(BandModel candidate, ParsedLocation userLocation, DateTime now)
    {
        if (candidate.NextEventDate is not { } eventDate || eventDate < now)
        {
            return 0;
        }

        return ParsedLocation.Parse(candidate.NextEventLocation).MatchAgainst(userLocation) switch
        {
            LocationMatch.City => 1.0,
            LocationMatch.Country => 0.6,
            _ => 0.2
        };
    }

    /// <summary>
    /// Genre overlap (Jaccard) between two candidates, plus a bump when both came from the same seed artist.
    /// </summary>
    internal static double Similarity(BandModel a, BandModel b, HashSet<string> genresA, HashSet<string> genresB)
    {
        var (smaller, larger) = genresA.Count <= genresB.Count ? (genresA, genresB) : (genresB, genresA);
        var intersection = smaller.Count(larger.Contains);
        var union = genresA.Count + genresB.Count - intersection;
        var jaccard = union == 0 ? 0 : (double)intersection / union;

        var sameSeed = a.SimilarToArtistName is not null
            && string.Equals(a.SimilarToArtistName, b.SimilarToArtistName, StringComparison.OrdinalIgnoreCase);

        return Math.Min(1.0, jaccard + (sameSeed ? 0.5 : 0));
    }
}
