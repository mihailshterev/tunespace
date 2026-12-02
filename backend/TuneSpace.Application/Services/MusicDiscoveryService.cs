using System.Globalization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using TuneSpace.Application.Services.MusicDiscovery;
using TuneSpace.Core.Common;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Application.Services;

internal class MusicDiscoveryService(
    ITasteProfileService tasteProfileService,
    IRecommendationCandidateService candidateService,
    ICollaborativeFilteringService collaborativeFilteringService,
    IVectorSearchService vectorSearchService,
    IDataEnrichmentService dataEnrichmentService,
    IRecommendationScoringService scoringService,
    IAIRecommendationService aiRecommendationService,
    IAdaptiveLearningService adaptiveLearningService,
    IMemoryCache cache,
    ILogger<MusicDiscoveryService> logger) : IMusicDiscoveryService
{
    private readonly ITasteProfileService _tasteProfileService = tasteProfileService;
    private readonly IRecommendationCandidateService _candidateService = candidateService;
    private readonly ICollaborativeFilteringService _collaborativeFilteringService = collaborativeFilteringService;
    private readonly IVectorSearchService _vectorSearchService = vectorSearchService;
    private readonly IDataEnrichmentService _dataEnrichmentService = dataEnrichmentService;
    private readonly IRecommendationScoringService _scoringService = scoringService;
    private readonly IAIRecommendationService _aiRecommendationService = aiRecommendationService;
    private readonly IAdaptiveLearningService _adaptiveLearningService = adaptiveLearningService;
    private readonly IMemoryCache _cache = cache;
    private readonly ILogger<MusicDiscoveryService> _logger = logger;

    async Task<RecommendationResult> IMusicDiscoveryService.GetRecommendationsAsync(
        Guid userId,
        string? spotifyAccessToken,
        RecommendationRequest request,
        CancellationToken cancellationToken)
    {
        var cacheKey = BuildCacheKey(userId, !string.IsNullOrEmpty(spotifyAccessToken), request);
        if (_cache.TryGetValue(cacheKey, out RecommendationResult? cached) && cached is not null)
        {
            return await WithCoverImagesAsync(cached, cancellationToken);
        }

        if (request.Adventurousness is { } chosenAdventurousness)
        {
            await _adaptiveLearningService.SetAdventurousnessAsync(userId, chosenAdventurousness);
        }

        var profile = await _tasteProfileService.BuildAsync(userId, spotifyAccessToken, request, cancellationToken);
        var weights = await _adaptiveLearningService.GetUserScoringWeightsAsync(userId);

        var candidates = await GatherCandidatesAsync(profile, cancellationToken);
        candidates = [.. candidates.Where(candidate =>
            !profile.DislikedArtistNames.Contains(candidate.NormalizedName)
            && (request.IncludeKnownArtists || !profile.KnownArtistNames.Contains(candidate.NormalizedName)))];

        // Look up only the most promising external candidates on Last.fm, then drop mainstream artists.
        var external = candidates.Where(c => !c.IsRegistered).OrderByDescending(PreRank).Take(MusicDiscoveryConstants.MaxEnrichedCandidates).ToList();
        await _dataEnrichmentService.EnrichAsync(external, cancellationToken);

        var listenerLimit = MusicDiscoveryConstants.UndergroundListenerLimit(profile.Adventurousness);
        candidates = [.. candidates.Where(c => c.IsRegistered), .. external.Where(c => c.Listeners <= listenerLimit)];

        var recentlyRecommended = await _adaptiveLearningService.GetRecentlyRecommendedAsync(userId, MusicDiscoveryConstants.RecommendationCooldown);
        _scoringService.Score(candidates, profile, weights.FactorWeights, recentlyRecommended);

        var usedAI = request.UseAI && await ApplyAIAsync(profile, candidates, listenerLimit, cancellationToken);
        if (usedAI)
        {
            _scoringService.Score(candidates, profile, weights.FactorWeights, recentlyRecommended);
        }

        var count = Math.Clamp(request.MaxResults, 1, MusicDiscoveryConstants.MaxRecommendations);
        var diversity = Math.Clamp(weights.DiversityFactor * 2, 0.2, 0.6);
        var selected = _scoringService.SelectDiverse(candidates, count, diversity, MusicDiscoveryConstants.MinRegisteredBandShare);

        AddFinalReasons(selected, profile);
        await _adaptiveLearningService.RecordImpressionsAsync(userId, selected);
        await IndexExternalArtistsAsync(selected, cancellationToken);

        var result = new RecommendationResult(selected, profile.Sources, profile.Adventurousness, profile.Location.ToString(), usedAI);
        _cache.Set(cacheKey, result, MusicDiscoveryConstants.ResultCacheDuration);
        return await WithCoverImagesAsync(result, cancellationToken);
    }

    /// <summary>
    /// Cover images can be large, so they're loaded per request instead of being kept in the cached result.
    /// </summary>
    private async Task<RecommendationResult> WithCoverImagesAsync(RecommendationResult result, CancellationToken cancellationToken)
    {
        return result with { CoverImages = await _candidateService.LoadCoverImagesAsync(result.Recommendations, cancellationToken) };
    }

    async Task IMusicDiscoveryService.TrackInteractionsAsync(Guid userId, IReadOnlyList<RecommendationInteraction> interactions)
    {
        foreach (var interaction in interactions)
        {
            await _adaptiveLearningService.ProcessInteractionAsync(userId, interaction);
        }

        // A rejected artist must disappear right away, so cached lists are dropped.
        if (interactions.Any(i => i.InteractionType is "dislike" or "thumbs_down" or "negative" or "not_interested"))
        {
            _cache.Remove(CacheVersionKey(userId));
        }
    }

    private async Task<List<BandModel>> GatherCandidatesAsync(TasteProfile profile, CancellationToken cancellationToken)
    {
        // Sources backed by the database share one DbContext, so they run one after another.
        var registered = await SafeAsync(() => _candidateService.GetRegisteredBandsAsync(profile, cancellationToken), "registered bands");
        var collaborative = await SafeAsync(() => _collaborativeFilteringService.GetRecommendationsAsync(profile, 40, cancellationToken), "collaborative filtering");
        var vector = await SafeAsync(() => _vectorSearchService.FindSimilarToProfileAsync(profile, 30, cancellationToken), "vector search");

        foreach (var band in vector)
        {
            band.AddSource(band.IsRegistered ? RecommendationSourceNames.TuneSpace : RecommendationSourceNames.Vector);
        }

        // External APIs run in parallel.
        var similarTask = SafeAsync(() => _candidateService.GetSimilarArtistsAsync(profile, cancellationToken), "similar artists");
        var localTask = SafeAsync(() => _candidateService.GetLocalSceneAsync(profile, cancellationToken), "local scene");
        var undergroundTask = SafeAsync(() => _candidateService.GetUndergroundAsync(profile, cancellationToken), "underground");
        await Task.WhenAll(similarTask, localTask, undergroundTask);

        return Merge([registered, collaborative, vector, await similarTask, await localTask, await undergroundTask]);
    }

    /// <summary>
    /// Combines candidates found by several sources into one, keeping the strongest signal of each kind.
    /// Registered bands win the merge so their ID and TuneSpace data are kept.
    /// </summary>
    internal static List<BandModel> Merge(IEnumerable<List<BandModel>> sources)
    {
        var merged = new Dictionary<string, BandModel>(StringComparer.Ordinal);

        foreach (var candidate in sources.SelectMany(source => source))
        {
            var key = candidate.NormalizedName;
            if (key.Length == 0)
            {
                continue;
            }

            if (!merged.TryGetValue(key, out var existing))
            {
                merged[key] = candidate;
                continue;
            }

            var (target, other) = !existing.IsRegistered && candidate.IsRegistered ? (candidate, existing) : (existing, candidate);
            merged[key] = target;

            foreach (var source in other.Sources)
            {
                target.AddSource(source);
            }

            foreach (var reason in other.Reasons)
            {
                target.AddReason(reason);
            }

            target.Genres = [.. target.Genres.Union(other.Genres, StringComparer.OrdinalIgnoreCase)];
            target.FanOverlapScore = Math.Max(target.FanOverlapScore, other.FanOverlapScore);
            target.VectorSimilarity = Max(target.VectorSimilarity, other.VectorSimilarity);
            target.IsNewRelease |= other.IsNewRelease;
            target.Listeners = Math.Max(target.Listeners, other.Listeners);

            if (other.SimilarityMatch > target.SimilarityMatch)
            {
                target.SimilarityMatch = other.SimilarityMatch;
                target.SimilarToArtistName = other.SimilarToArtistName;
            }

            if (string.IsNullOrWhiteSpace(target.Location))
            {
                target.Location = other.Location;
            }

            if (string.IsNullOrWhiteSpace(target.ImageUrl))
            {
                target.ImageUrl = other.ImageUrl;
            }

            if (string.IsNullOrWhiteSpace(target.ExternalUrl))
            {
                target.ExternalUrl = other.ExternalUrl;
            }

            foreach (var (site, url) in other.ExternalUrls)
            {
                target.ExternalUrls.TryAdd(site, url);
            }
        }

        return [.. merged.Values];
    }

    private async Task<bool> ApplyAIAsync(TasteProfile profile, List<BandModel> candidates, int listenerLimit, CancellationToken cancellationToken)
    {
        var top = candidates.OrderByDescending(c => c.RelevanceScore).Take(MusicDiscoveryConstants.AIRerankCandidates).ToList();
        // Suggestions are only trusted after a Last.fm check, so none are asked for while Last.fm is off
        // (its API is Pro-only since 1 Dec 2026, see LastFmOptions.Enabled).
        var maxSuggestions = _dataEnrichmentService.IsAvailable ? MusicDiscoveryConstants.AIMaxSuggestions : 0;
        var result = await _aiRecommendationService.RerankAndExplainAsync(profile, top, maxSuggestions, cancellationToken);

        if (result is null)
        {
            return false;
        }

        foreach (var candidate in top)
        {
            if (result.Rankings.TryGetValue(candidate.NormalizedName, out var ranking))
            {
                candidate.AIConfidence = ranking.Score;
                if (!string.IsNullOrWhiteSpace(ranking.Reason))
                {
                    candidate.Reasons.Insert(0, ranking.Reason);
                }
            }
        }

        var knownNames = candidates.Select(c => c.NormalizedName).ToHashSet(StringComparer.Ordinal);

        foreach (var suggestion in result.Suggestions)
        {
            // Every suggestion must exist on Last.fm and be underground enough; invented names don't survive this.
            var verified = await _dataEnrichmentService.VerifyArtistAsync(suggestion.Name);
            if (verified is null || verified.Listeners > listenerLimit)
            {
                continue;
            }

            var normalized = MusicTextNormalizer.NormalizeArtistName(verified.Name);
            if (knownNames.Contains(normalized) || profile.KnownArtistNames.Contains(normalized) || profile.DislikedArtistNames.Contains(normalized))
            {
                continue;
            }

            var pick = new BandModel
            {
                Name = verified.Name,
                Listeners = verified.Listeners,
                PlayCount = verified.PlayCount,
                Genres = MusicTextNormalizer.NormalizeGenres(verified.Genres),
                ExternalUrl = verified.ExternalUrl,
                ExternalUrls = string.IsNullOrEmpty(verified.ExternalUrl) ? [] : new Dictionary<string, string> { ["lastfm"] = verified.ExternalUrl },
                AIConfidence = MusicDiscoveryConstants.AISuggestionConfidence
            };
            pick.AddSource(RecommendationSourceNames.AIPick);
            pick.AddReason(suggestion.Reason);

            candidates.Add(pick);
            knownNames.Add(normalized);
        }

        return true;
    }

    /// <summary>
    /// Adds reasons that come from the final factors (location, shows, being new), keeping the three most useful.
    /// </summary>
    internal static void AddFinalReasons(IEnumerable<BandModel> bands, TasteProfile profile)
    {
        foreach (var band in bands)
        {
            var reasons = new List<string>();
            var bandLocation = ParsedLocation.Parse(band.Location);

            switch (bandLocation.MatchAgainst(profile.Location))
            {
                case LocationMatch.City:
                    reasons.Add($"Local to {bandLocation.City}");
                    break;
                case LocationMatch.Country:
                    reasons.Add($"From {bandLocation}");
                    break;
            }

            if (band.NextEventDate is { } eventDate)
            {
                var eventLocation = ParsedLocation.Parse(band.NextEventLocation);
                var date = eventDate.ToString("d MMM", CultureInfo.InvariantCulture);
                reasons.Add(eventLocation.MatchAgainst(profile.Location) != LocationMatch.None
                    ? $"Playing {eventLocation.City ?? eventLocation.Country} on {date}"
                    : $"Next show on {date}");
            }

            if (RecommendationScoringService.NewOnPlatform(band.RegisteredAt, DateTime.UtcNow) > 0)
            {
                reasons.Add("New on TuneSpace");
            }

            if (!band.IsRegistered && band.Listeners is > 0 and < 5000)
            {
                reasons.Add($"Only {band.Listeners.ToString("N0", CultureInfo.InvariantCulture)} listeners on Last.fm");
            }

            // The source's main reason (or the AI's explanation) first, then location and shows, then the rest.
            band.Reasons = [.. band.Reasons.Take(1)
                .Concat(reasons)
                .Concat(band.Reasons.Skip(1))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(3)];

            if (band.Reasons.Count == 0 && band.IsRegistered)
            {
                band.Reasons.Add("On TuneSpace");
            }
        }
    }

    private async Task IndexExternalArtistsAsync(IEnumerable<BandModel> bands, CancellationToken cancellationToken)
    {
        // Rows are created without an embedding; the background indexer embeds them in batches.
        foreach (var band in bands.Where(b => !b.IsRegistered))
        {
            try
            {
                await _vectorSearchService.IndexArtistAsync(band, band.Sources.FirstOrDefault() ?? "External", cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Could not add an artist to the vector index");
            }
        }
    }

    private async Task<List<BandModel>> SafeAsync(Func<Task<List<BandModel>>> source, string name)
    {
        try
        {
            return await source();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Recommendation source {Source} failed", name);
            return [];
        }
    }

    /// <summary>
    /// Orders external candidates by the evidence gathered so far, to decide which ones are worth a Last.fm lookup.
    /// </summary>
    private static double PreRank(BandModel candidate)
    {
        return candidate.SimilarityMatch
            + candidate.FanOverlapScore
            + (candidate.VectorSimilarity ?? 0)
            + (0.3 * candidate.Sources.Count)
            + (candidate.Sources.Contains(RecommendationSourceNames.LocalScene) ? 0.3 : 0);
    }

    private string BuildCacheKey(Guid userId, bool hasSpotify, RecommendationRequest request)
    {
        var version = _cache.GetOrCreate(CacheVersionKey(userId), entry =>
        {
            entry.SlidingExpiration = TimeSpan.FromHours(1);
            return Guid.NewGuid();
        });

        return string.Join('|',
            "recommendations",
            userId,
            version,
            hasSpotify,
            string.Join(',', request.Genres.Select(g => g.ToLowerInvariant()).Order()),
            string.Join(',', request.PreferredArtists.Select(a => a.ToLowerInvariant()).Order()),
            request.Location?.ToLowerInvariant(),
            request.Adventurousness?.ToString("F2", CultureInfo.InvariantCulture),
            request.IncludeKnownArtists,
            request.MaxResults,
            request.UseAI);
    }

    private static string CacheVersionKey(Guid userId) => $"recommendations-version:{userId}";

    private static double? Max(double? a, double? b) => a is null ? b : b is null ? a : Math.Max(a.Value, b.Value);
}
