using TuneSpace.Core.Common;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class CollaborativeFilteringService(
    IBandFollowRepository bandFollowRepository,
    IBandRepository bandRepository,
    IRecommendationFeedbackRepository feedbackRepository) : ICollaborativeFilteringService
{
    private readonly IBandFollowRepository _bandFollowRepository = bandFollowRepository;
    private readonly IBandRepository _bandRepository = bandRepository;
    private readonly IRecommendationFeedbackRepository _feedbackRepository = feedbackRepository;

    async Task<List<BandModel>> ICollaborativeFilteringService.GetRecommendationsAsync(TasteProfile profile, int limit, CancellationToken cancellationToken)
    {
        var results = new List<BandModel>();
        results.AddRange(await GetCoFollowedBandsAsync(profile, cancellationToken));
        results.AddRange(await GetCoLikedArtistsAsync(profile, cancellationToken));

        var maxScore = results.Select(band => band.FanOverlapScore).DefaultIfEmpty(0).Max();
        if (maxScore > 0)
        {
            foreach (var band in results)
            {
                band.FanOverlapScore /= maxScore;
            }
        }

        return [.. results.OrderByDescending(band => band.FanOverlapScore).Take(limit)];
    }

    /// <summary>
    /// Item-to-item co-following: for every other user who follows one of my bands, each band they also follow
    /// gets credit proportional to how much their follows overlap with mine, damped by how many bands they follow.
    /// </summary>
    private async Task<List<BandModel>> GetCoFollowedBandsAsync(TasteProfile profile, CancellationToken cancellationToken)
    {
        if (profile.FollowedBandIds.Count == 0)
        {
            return [];
        }

        var sharedFollows = await _bandFollowRepository.GetFollowsOfBandsAsync(profile.FollowedBandIds, profile.UserId, cancellationToken);
        if (sharedFollows.Count == 0)
        {
            return [];
        }

        var overlapByUser = sharedFollows.GroupBy(f => f.UserId).ToDictionary(g => g.Key, g => g.Select(f => f.BandId).ToList());
        var theirFollows = await _bandFollowRepository.GetFollowsByUsersAsync(overlapByUser.Keys, cancellationToken);

        var followCountByUser = theirFollows.GroupBy(f => f.UserId).ToDictionary(g => g.Key, g => g.Count());
        var scores = new Dictionary<Guid, double>();
        var sharedBandVotes = new Dictionary<Guid, Dictionary<Guid, int>>();

        foreach (var follow in theirFollows.Where(f => !profile.FollowedBandIds.Contains(f.BandId)))
        {
            var overlap = overlapByUser[follow.UserId];
            scores[follow.BandId] = scores.GetValueOrDefault(follow.BandId) + (overlap.Count / Math.Sqrt(followCountByUser[follow.UserId]));

            var votes = sharedBandVotes.TryGetValue(follow.BandId, out var existing) ? existing : sharedBandVotes[follow.BandId] = [];
            foreach (var sharedBand in overlap)
            {
                votes[sharedBand] = votes.GetValueOrDefault(sharedBand) + 1;
            }
        }

        if (scores.Count == 0)
        {
            return [];
        }

        var bands = (await _bandRepository.GetRecommendationCandidatesByIdsAsync(
                [.. scores.Keys, .. profile.FollowedBandIds], DateTime.UtcNow + RecommendationCandidateService.EventHorizon, cancellationToken))
            .ToDictionary(band => band.Id);

        var results = new List<BandModel>();
        foreach (var (bandId, score) in scores)
        {
            if (!bands.TryGetValue(bandId, out var band))
            {
                continue;
            }

            var model = RecommendationCandidateService.FromRegisteredBand(band);
            model.FanOverlapScore = score;
            model.AddSource(RecommendationSourceNames.FansAlsoFollow);

            var topSharedBand = sharedBandVotes[bandId].OrderByDescending(kvp => kvp.Value).First().Key;
            if (bands.TryGetValue(topSharedBand, out var shared))
            {
                model.AddReason($"Fans of {shared.Name} also follow them");
            }

            results.Add(model);
        }

        return results;
    }

    /// <summary>
    /// The same idea for external artists, using positive feedback on recommendations instead of follows.
    /// </summary>
    private async Task<List<BandModel>> GetCoLikedArtistsAsync(TasteProfile profile, CancellationToken cancellationToken)
    {
        var since = DateTime.UtcNow.AddDays(-180);

        var myLikedNames = await _feedbackRepository.GetLikedBandNamesAsync(profile.UserId, since, cancellationToken);
        if (myLikedNames.Count == 0)
        {
            return [];
        }

        var displayNames = myLikedNames
            .GroupBy(name => name.ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());
        var myLikes = displayNames.Keys.ToList();

        var otherLikes = await _feedbackRepository.GetLikesOfArtistsByOthersAsync(profile.UserId, myLikes, since, cancellationToken);
        if (otherLikes.Count == 0)
        {
            return [];
        }

        var overlapByUser = otherLikes.GroupBy(l => l.UserId).ToDictionary(g => g.Key, g => g.Select(l => l.LowerCaseName).Distinct().ToList());
        var theirLikes = await _feedbackRepository.GetLikesByUsersAsync(overlapByUser.Keys, since, cancellationToken);

        var likeCountByUser = theirLikes.GroupBy(l => l.UserId).ToDictionary(g => g.Key, g => g.Count());
        var candidates = new Dictionary<string, BandModel>(StringComparer.OrdinalIgnoreCase);

        foreach (var like in theirLikes.Where(l => !myLikes.Contains(l.BandName.ToLowerInvariant())))
        {
            var overlap = overlapByUser[like.UserId];
            if (!candidates.TryGetValue(like.BandName, out var model))
            {
                model = new BandModel { Name = like.BandName, Genres = MusicTextNormalizer.NormalizeGenres(like.Genres) };
                model.AddSource(RecommendationSourceNames.FansAlsoFollow);
                model.AddReason($"Listeners who liked {displayNames.GetValueOrDefault(overlap[0], overlap[0])} also liked them");
                candidates[like.BandName] = model;
            }

            model.FanOverlapScore += overlap.Count / Math.Sqrt(likeCountByUser[like.UserId]);
        }

        return [.. candidates.Values];
    }
}
