using Microsoft.EntityFrameworkCore;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Infrastructure.Data;
using TuneSpace.Core.Models;

namespace TuneSpace.Infrastructure.Repositories;

internal class BandFollowRepository(TuneSpaceDbContext context) : IBandFollowRepository
{
    private readonly TuneSpaceDbContext _context = context;

    async Task<BandFollow?> IBandFollowRepository.GetBandFollowAsync(Guid userId, Guid bandId)
    {
        return await _context.BandFollows
            .FirstOrDefaultAsync(bf => bf.UserId == userId && bf.BandId == bandId);
    }

    async Task<List<User>> IBandFollowRepository.GetBandFollowersAsync(Guid bandId)
    {
        return await _context.BandFollows
            .Where(bf => bf.BandId == bandId)
            .Include(bf => bf.User)
            .Select(bf => bf.User)
            .ToListAsync();
    }

    async Task<List<Band>> IBandFollowRepository.GetUserFollowedBandsAsync(Guid userId)
    {
        return await _context.BandFollows
            .Where(bf => bf.UserId == userId)
            .Include(bf => bf.Band)
            .Select(bf => bf.Band)
            .ToListAsync();
    }

    async Task<int> IBandFollowRepository.GetBandFollowerCountAsync(Guid bandId)
    {
        return await _context.BandFollows
            .CountAsync(bf => bf.BandId == bandId);
    }

    async Task<int> IBandFollowRepository.GetUserFollowedBandsCountAsync(Guid userId)
    {
        return await _context.BandFollows
            .CountAsync(bf => bf.UserId == userId);
    }

    async Task<bool> IBandFollowRepository.IsFollowingBandAsync(Guid userId, Guid bandId)
    {
        return await _context.BandFollows
            .AnyAsync(bf => bf.UserId == userId && bf.BandId == bandId);
    }

    async Task<BandFollow> IBandFollowRepository.InsertBandFollowAsync(BandFollow bandFollow)
    {
        _context.BandFollows.Add(bandFollow);
        await _context.SaveChangesAsync();
        return bandFollow;
    }

    async Task<bool> IBandFollowRepository.DeleteBandFollowAsync(Guid userId, Guid bandId)
    {
        var bandFollow = await _context.BandFollows
            .FirstOrDefaultAsync(bf => bf.UserId == userId && bf.BandId == bandId);

        if (bandFollow is null)
        {
            return false;
        }

        _context.BandFollows.Remove(bandFollow);
        await _context.SaveChangesAsync();
        return true;
    }

    async Task<List<FollowedBandInfo>> IBandFollowRepository.GetFollowedBandInfoAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.BandFollows
            .AsNoTracking()
            .Where(follow => follow.UserId == userId)
            .Select(follow => new FollowedBandInfo(follow.BandId, follow.Band.Name, follow.Band.Genre))
            .ToListAsync(cancellationToken);
    }

    async Task<List<Guid>> IBandFollowRepository.GetFollowerIdsAsync(Guid bandId, CancellationToken cancellationToken)
    {
        return await _context.BandFollows
            .AsNoTracking()
            .Where(follow => follow.BandId == bandId)
            .Select(follow => follow.UserId)
            .ToListAsync(cancellationToken);
    }

    async Task<List<FollowPair>> IBandFollowRepository.GetFollowsOfBandsAsync(IReadOnlyCollection<Guid> bandIds, Guid excludedUserId, CancellationToken cancellationToken)
    {
        var ids = bandIds.ToList();
        return await _context.BandFollows
            .AsNoTracking()
            .Where(follow => ids.Contains(follow.BandId) && follow.UserId != excludedUserId)
            .Select(follow => new FollowPair(follow.UserId, follow.BandId))
            .ToListAsync(cancellationToken);
    }

    async Task<List<FollowPair>> IBandFollowRepository.GetFollowsByUsersAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.ToList();
        return await _context.BandFollows
            .AsNoTracking()
            .Where(follow => ids.Contains(follow.UserId))
            .Select(follow => new FollowPair(follow.UserId, follow.BandId))
            .ToListAsync(cancellationToken);
    }

    async Task<List<NamedCount>> IBandFollowRepository.GetTopBandsFollowedByAsync(
        IReadOnlyCollection<Guid> userIds, Guid excludedBandId, int minFollowers, int take, CancellationToken cancellationToken)
    {
        var ids = userIds.ToList();
        return await _context.BandFollows
            .AsNoTracking()
            .Where(follow => ids.Contains(follow.UserId) && follow.BandId != excludedBandId)
            .GroupBy(follow => follow.Band.Name)
            .Where(group => group.Count() >= minFollowers)
            // Ordered before projecting: EF can't sort on a property of a record built in the projection.
            .OrderByDescending(group => group.Count())
            .Take(take)
            .Select(group => new NamedCount(group.Key, group.Count()))
            .ToListAsync(cancellationToken);
    }

    async Task<List<Guid>> IBandFollowRepository.GetFollowerIdsOfBandsNamedAsync(
        IReadOnlyCollection<string> bandNames, IReadOnlyCollection<Guid> excludedUserIds, CancellationToken cancellationToken)
    {
        var names = bandNames.ToList();
        var excluded = excludedUserIds.ToList();
        return await _context.BandFollows
            .AsNoTracking()
            .Where(follow => names.Contains(follow.Band.Name) && !excluded.Contains(follow.UserId))
            .Select(follow => follow.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
