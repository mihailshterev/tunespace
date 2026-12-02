using Microsoft.EntityFrameworkCore;
using TuneSpace.Core.Common;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class CollaborativeFilteringService(TuneSpaceDbContext dbContext) : ICollaborativeFilteringService
{
    private readonly TuneSpaceDbContext _dbContext = dbContext;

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

        var myBands = profile.FollowedBandIds.ToList();

        var sharedFollows = await _dbContext.BandFollows
            .AsNoTracking()
            .Where(follow => myBands.Contains(follow.BandId) && follow.UserId != profile.UserId)
            .Select(follow => new { follow.UserId, follow.BandId })
            .ToListAsync(cancellationToken);

        if (sharedFollows.Count == 0)
        {
            return [];
        }

        var overlapByUser = sharedFollows.GroupBy(f => f.UserId).ToDictionary(g => g.Key, g => g.Select(f => f.BandId).ToList());
        var otherUserIds = overlapByUser.Keys.ToList();

        var theirFollows = await _dbContext.BandFollows
            .AsNoTracking()
            .Where(follow => otherUserIds.Contains(follow.UserId))
            .Select(follow => new { follow.UserId, follow.BandId })
            .ToListAsync(cancellationToken);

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

        var candidateIds = scores.Keys.ToList();
        var bandNames = await _dbContext.Bands
            .AsNoTracking()
            .Where(band => candidateIds.Contains(band.Id) || myBands.Contains(band.Id))
            .Select(band => new { band.Id, band.Name, band.Genre, band.City, band.Country, band.Description, band.CreatedAt })
            .ToDictionaryAsync(band => band.Id, cancellationToken);

        var results = new List<BandModel>();
        foreach (var (bandId, score) in scores)
        {
            if (!bandNames.TryGetValue(bandId, out var band))
            {
                continue;
            }

            var model = new BandModel
            {
                Id = band.Id.ToString(),
                Name = band.Name,
                Genres = MusicTextNormalizer.NormalizeGenres(band.Genre.Split(',')),
                Location = ParsedLocation.FromParts(band.City, band.Country).ToString(),
                Description = band.Description,
                IsRegistered = true,
                RegisteredAt = band.CreatedAt,
                FanOverlapScore = score
            };
            model.AddSource(RecommendationSourceNames.FansAlsoFollow);

            var topSharedBand = sharedBandVotes[bandId].OrderByDescending(kvp => kvp.Value).First().Key;
            if (bandNames.TryGetValue(topSharedBand, out var shared))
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

        var myLikedNames = await _dbContext.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId == profile.UserId && f.FeedbackType == FeedbackType.Positive && f.FeedbackAt > since)
            .Select(f => f.BandName)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (myLikedNames.Count == 0)
        {
            return [];
        }

        var displayNames = myLikedNames
            .GroupBy(name => name.ToLowerInvariant())
            .ToDictionary(g => g.Key, g => g.First());
        var myLikes = displayNames.Keys.ToList();

        var otherLikes = await _dbContext.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId != profile.UserId && f.FeedbackType == FeedbackType.Positive && f.FeedbackAt > since)
            .Where(f => myLikes.Contains(f.BandName.ToLower()))
            .Select(f => new { f.UserId, Name = f.BandName.ToLower() })
            .ToListAsync(cancellationToken);

        if (otherLikes.Count == 0)
        {
            return [];
        }

        var overlapByUser = otherLikes.GroupBy(l => l.UserId).ToDictionary(g => g.Key, g => g.Select(l => l.Name).Distinct().ToList());
        var otherUserIds = overlapByUser.Keys.ToList();

        var theirLikes = await _dbContext.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => otherUserIds.Contains(f.UserId) && f.FeedbackType == FeedbackType.Positive && f.FeedbackAt > since)
            .Select(f => new { f.UserId, f.BandName, f.RecommendedGenres })
            .ToListAsync(cancellationToken);

        var likeCountByUser = theirLikes.GroupBy(l => l.UserId).ToDictionary(g => g.Key, g => g.Count());
        var candidates = new Dictionary<string, BandModel>(StringComparer.OrdinalIgnoreCase);

        foreach (var like in theirLikes.Where(l => !myLikes.Contains(l.BandName.ToLowerInvariant())))
        {
            var overlap = overlapByUser[like.UserId];
            if (!candidates.TryGetValue(like.BandName, out var model))
            {
                model = new BandModel { Name = like.BandName, Genres = MusicTextNormalizer.NormalizeGenres(like.RecommendedGenres) };
                model.AddSource(RecommendationSourceNames.FansAlsoFollow);
                model.AddReason($"Listeners who liked {displayNames.GetValueOrDefault(overlap[0], overlap[0])} also liked them");
                candidates[like.BandName] = model;
            }

            model.FanOverlapScore += overlap.Count / Math.Sqrt(likeCountByUser[like.UserId]);
        }

        return [.. candidates.Values];
    }
}
