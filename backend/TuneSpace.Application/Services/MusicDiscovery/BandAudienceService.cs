using Microsoft.EntityFrameworkCore;
using TuneSpace.Core.Common;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class BandAudienceService(TuneSpaceDbContext dbContext) : IBandAudienceService
{
    private readonly TuneSpaceDbContext _dbContext = dbContext;

    /// <summary>Genres and locations shared by fewer listeners than this are left out so no one can be singled out.</summary>
    private const int MinGroupSize = 3;
    private const int MaxProfilesScanned = 5000;

    async Task<AudienceInsights?> IBandAudienceService.GetInsightsAsync(Guid bandId, Guid userId, bool isAdmin, CancellationToken cancellationToken)
    {
        var band = await _dbContext.Bands
            .AsNoTracking()
            .Where(b => b.Id == bandId)
            .Select(b => new { b.Name, b.Genre, IsMember = b.Members.Any(m => m.Id == userId) })
            .FirstOrDefaultAsync(cancellationToken);

        if (band is null || (!band.IsMember && !isAdmin))
        {
            return null;
        }

        var bandGenres = MusicTextNormalizer.NormalizeGenres(band.Genre.Split(','));

        var followerIds = await _dbContext.BandFollows
            .AsNoTracking()
            .Where(f => f.BandId == bandId)
            .Select(f => f.UserId)
            .ToListAsync(cancellationToken);

        var fansAlsoFollow = await _dbContext.BandFollows
            .AsNoTracking()
            .Where(f => followerIds.Contains(f.UserId) && f.BandId != bandId)
            .GroupBy(f => f.Band.Name)
            .Where(g => g.Count() >= MinGroupSize)
            .Select(g => new NamedCount(g.Key, g.Count()))
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync(cancellationToken);

        var relatedBandNames = fansAlsoFollow.Select(x => x.Name).ToList();
        var relatedFanIds = await _dbContext.BandFollows
            .AsNoTracking()
            .Where(f => relatedBandNames.Contains(f.Band.Name) && !followerIds.Contains(f.UserId) && f.UserId != userId)
            .Select(f => f.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var profiles = await _dbContext.RecommendationContexts
            .AsNoTracking()
            .OrderByDescending(c => c.LastUpdated)
            .Take(MaxProfilesScanned)
            .Select(c => new { c.UserId, c.UserGenres, c.UserLocation })
            .ToListAsync(cancellationToken);

        var followerSet = followerIds.ToHashSet();

        var topFanGenres = profiles
            .Where(p => followerSet.Contains(p.UserId))
            .SelectMany(p => MusicTextNormalizer.NormalizeGenres(p.UserGenres))
            .GroupBy(genre => genre)
            .Select(g => new NamedCount(g.Key, g.Count()))
            .Where(x => x.Count >= MinGroupSize)
            .OrderByDescending(x => x.Count)
            .Take(8)
            .ToList();

        var potentialFans = profiles
            .Where(p => !followerSet.Contains(p.UserId) && p.UserId != userId)
            .Where(p => relatedFanIds.Contains(p.UserId)
                || MusicTextNormalizer.NormalizeGenres(p.UserGenres).Take(10).Intersect(bandGenres).Any())
            .ToList();

        var potentialFanLocations = potentialFans
            .Select(p => ParsedLocation.Parse(p.UserLocation))
            .Where(location => !location.IsEmpty)
            .GroupBy(location => location.ToString(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new NamedCount(g.Key, g.Count()))
            .Where(x => x.Count >= MinGroupSize)
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToList();

        var since = DateTime.UtcNow.AddDays(-30);
        var bandIdText = bandId.ToString();
        var bandNamePattern = LikePattern.Escape(band.Name);
        var reactions = await _dbContext.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.RecommendedAt > since
                && (f.BandId == bandIdText || EF.Functions.ILike(f.BandName, bandNamePattern, LikePattern.EscapeCharacter)))
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Shown = g.Count(),
                Positive = g.Count(f => f.FeedbackType == FeedbackType.Positive || f.FollowedBand)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var potentialFanCount = potentialFans.Select(p => p.UserId).Union(relatedFanIds).Distinct().Count();

        return new AudienceInsights(
            followerIds.Count,
            potentialFanCount,
            reactions?.Shown ?? 0,
            reactions?.Positive ?? 0,
            topFanGenres,
            potentialFanLocations,
            fansAlsoFollow);
    }
}
