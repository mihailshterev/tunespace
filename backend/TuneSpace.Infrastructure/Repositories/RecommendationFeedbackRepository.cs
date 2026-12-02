using Microsoft.EntityFrameworkCore;
using TuneSpace.Core.Common;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Core.Models;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Infrastructure.Repositories;

internal class RecommendationFeedbackRepository(TuneSpaceDbContext context) : IRecommendationFeedbackRepository
{
    private readonly TuneSpaceDbContext _context = context;

    async Task IRecommendationFeedbackRepository.InsertRangeAsync(IEnumerable<RecommendationFeedback> impressions)
    {
        _context.RecommendationFeedbacks.AddRange(impressions);
        await _context.SaveChangesAsync();
    }

    void IRecommendationFeedbackRepository.Add(RecommendationFeedback impression)
    {
        _context.RecommendationFeedbacks.Add(impression);
    }

    async Task<List<(string BandName, DateTime RecommendedAt)>> IRecommendationFeedbackRepository.GetRecommendedSinceAsync(Guid userId, DateTime since)
    {
        var shown = await _context.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.RecommendedAt > since)
            .Select(f => new { f.BandName, f.RecommendedAt })
            .ToListAsync();

        return [.. shown.Select(f => (f.BandName, f.RecommendedAt))];
    }

    async Task<RecommendationFeedback?> IRecommendationFeedbackRepository.GetLatestImpressionAsync(Guid userId, string bandName, DateTime since)
    {
        var pattern = LikePattern.Escape(bandName);

        return await _context.RecommendationFeedbacks
            .Where(f => f.UserId == userId && f.RecommendedAt > since
                && EF.Functions.ILike(f.BandName, pattern, LikePattern.EscapeCharacter))
            .OrderByDescending(f => f.RecommendedAt)
            .FirstOrDefaultAsync();
    }

    async Task<List<RecommendationFeedback>> IRecommendationFeedbackRepository.GetFeedbackGivenSinceAsync(Guid userId, DateTime since, CancellationToken cancellationToken)
    {
        return await _context.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.FeedbackAt != null && f.FeedbackAt > since)
            .ToListAsync(cancellationToken);
    }

    async Task<List<RecommendationFeedback>> IRecommendationFeedbackRepository.GetAnsweredImpressionsSinceAsync(Guid userId, DateTime since)
    {
        return await _context.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.FeedbackAt != null && f.RecommendedAt > since)
            .ToListAsync();
    }

    async Task<int> IRecommendationFeedbackRepository.DeleteUnansweredBeforeAsync(Guid userId, DateTime before)
    {
        return await _context.RecommendationFeedbacks
            .Where(f => f.UserId == userId && f.FeedbackAt == null && f.RecommendedAt < before)
            .ExecuteDeleteAsync();
    }

    async Task<List<string>> IRecommendationFeedbackRepository.GetLikedBandNamesAsync(Guid userId, DateTime since, CancellationToken cancellationToken)
    {
        return await _context.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.FeedbackType == FeedbackType.Positive && f.FeedbackAt > since)
            .Select(f => f.BandName)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    async Task<List<(Guid UserId, string LowerCaseName)>> IRecommendationFeedbackRepository.GetLikesOfArtistsByOthersAsync(
        Guid excludedUserId, IReadOnlyCollection<string> lowerCaseNames, DateTime since, CancellationToken cancellationToken)
    {
        var names = lowerCaseNames.ToList();

        var likes = await _context.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId != excludedUserId && f.FeedbackType == FeedbackType.Positive && f.FeedbackAt > since)
            .Where(f => names.Contains(f.BandName.ToLower()))
            .Select(f => new { f.UserId, Name = f.BandName.ToLower() })
            .ToListAsync(cancellationToken);

        return [.. likes.Select(l => (l.UserId, l.Name))];
    }

    async Task<List<LikedArtist>> IRecommendationFeedbackRepository.GetLikesByUsersAsync(IReadOnlyCollection<Guid> userIds, DateTime since, CancellationToken cancellationToken)
    {
        var ids = userIds.ToList();

        return await _context.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => ids.Contains(f.UserId) && f.FeedbackType == FeedbackType.Positive && f.FeedbackAt > since)
            .Select(f => new LikedArtist(f.UserId, f.BandName, f.RecommendedGenres))
            .ToListAsync(cancellationToken);
    }

    async Task<(int Shown, int Positive)> IRecommendationFeedbackRepository.GetReactionStatsAsync(string bandId, string bandName, DateTime since, CancellationToken cancellationToken)
    {
        var pattern = LikePattern.Escape(bandName);

        var stats = await _context.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.RecommendedAt > since
                && (f.BandId == bandId || EF.Functions.ILike(f.BandName, pattern, LikePattern.EscapeCharacter)))
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Shown = g.Count(),
                Positive = g.Count(f => f.FeedbackType == FeedbackType.Positive || f.FollowedBand)
            })
            .FirstOrDefaultAsync(cancellationToken);

        return stats is null ? (0, 0) : (stats.Shown, stats.Positive);
    }
}
