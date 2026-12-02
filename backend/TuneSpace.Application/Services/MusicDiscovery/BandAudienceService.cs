using TuneSpace.Core.Common;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class BandAudienceService(
    IBandRepository bandRepository,
    IBandFollowRepository bandFollowRepository,
    IRecommendationContextRepository recommendationContextRepository,
    IRecommendationFeedbackRepository feedbackRepository) : IBandAudienceService
{
    private readonly IBandRepository _bandRepository = bandRepository;
    private readonly IBandFollowRepository _bandFollowRepository = bandFollowRepository;
    private readonly IRecommendationContextRepository _recommendationContextRepository = recommendationContextRepository;
    private readonly IRecommendationFeedbackRepository _feedbackRepository = feedbackRepository;

    /// <summary>Genres and locations shared by fewer listeners than this are left out so no one can be singled out.</summary>
    private const int MinGroupSize = 3;
    private const int MaxProfilesScanned = 5000;

    async Task<AudienceInsights?> IBandAudienceService.GetInsightsAsync(Guid bandId, Guid userId, bool isAdmin, CancellationToken cancellationToken)
    {
        var band = await _bandRepository.GetMembershipInfoAsync(bandId, userId, cancellationToken);
        if (band is null || (!band.IsMember && !isAdmin))
        {
            return null;
        }

        var bandGenres = MusicTextNormalizer.NormalizeGenres(band.Genre.Split(','));

        var followerIds = await _bandFollowRepository.GetFollowerIdsAsync(bandId, cancellationToken);
        var followerSet = followerIds.ToHashSet();

        var fansAlsoFollow = await _bandFollowRepository.GetTopBandsFollowedByAsync(followerIds, bandId, MinGroupSize, 5, cancellationToken);

        var relatedFanIds = (await _bandFollowRepository.GetFollowerIdsOfBandsNamedAsync(
            [.. fansAlsoFollow.Select(x => x.Name)], [.. followerIds, userId], cancellationToken)).ToHashSet();

        var profiles = await _recommendationContextRepository.GetRecentListenerProfilesAsync(MaxProfilesScanned, cancellationToken);

        var topFanGenres = profiles
            .Where(p => followerSet.Contains(p.UserId))
            .SelectMany(p => MusicTextNormalizer.NormalizeGenres(p.Genres))
            .GroupBy(genre => genre)
            .Select(g => new NamedCount(g.Key, g.Count()))
            .Where(x => x.Count >= MinGroupSize)
            .OrderByDescending(x => x.Count)
            .Take(8)
            .ToList();

        var potentialFans = profiles
            .Where(p => !followerSet.Contains(p.UserId) && p.UserId != userId)
            .Where(p => relatedFanIds.Contains(p.UserId)
                || MusicTextNormalizer.NormalizeGenres(p.Genres).Take(10).Intersect(bandGenres).Any())
            .ToList();

        var potentialFanLocations = potentialFans
            .Select(p => ParsedLocation.Parse(p.Location))
            .Where(location => !location.IsEmpty)
            .GroupBy(location => location.ToString(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new NamedCount(g.Key, g.Count()))
            .Where(x => x.Count >= MinGroupSize)
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToList();

        var (shown, positive) = await _feedbackRepository.GetReactionStatsAsync(
            bandId.ToString(), band.Name, DateTime.UtcNow.AddDays(-30), cancellationToken);

        var potentialFanCount = potentialFans.Select(p => p.UserId).Union(relatedFanIds).Distinct().Count();

        return new AudienceInsights(
            followerIds.Count,
            potentialFanCount,
            shown,
            positive,
            topFanGenres,
            potentialFanLocations,
            fansAlsoFollow);
    }
}
