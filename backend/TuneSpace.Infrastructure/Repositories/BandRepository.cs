using Microsoft.EntityFrameworkCore;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Enums;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Core.Models;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Infrastructure.Repositories;

internal class BandRepository(TuneSpaceDbContext context) : IBandRepository
{
    private readonly TuneSpaceDbContext _context = context;

    async Task<List<Band>> IBandRepository.GetAllBandsAsync()
    {
        return await _context.Bands.ToListAsync();
    }

    async Task<List<Band>> IBandRepository.GetBandsByGenreAsync(string genre)
    {
        return await _context.Bands
            .Where(b => b.Genre != null && b.Genre.Contains(genre))
            .ToListAsync();
    }

    async Task<List<Band>> IBandRepository.GetBandsByLocationAsync(string location)
    {
        return await _context.Bands
            .Where(b => (b.Country != null && b.Country.Contains(location)) ||
                        (b.City != null && b.City.Contains(location)))
            .ToListAsync();
    }

    async Task<List<Band>> IBandRepository.GetBandsByGenreAndLocationAsync(string genre, string location)
    {
        return await _context.Bands
            .Where(b =>
                b.Genre != null && b.Genre.Contains(genre) &&
                ((b.Country != null && b.Country.Contains(location)) ||
                 (b.City != null && b.City.Contains(location))))
            .ToListAsync();
    }

    async Task<Band?> IBandRepository.GetBandByNameAsync(string name)
    {
        return await _context.Bands.FirstOrDefaultAsync(b => b.Name == name);
    }

    async Task<Band?> IBandRepository.GetBandByIdAsync(Guid id)
    {
        return await _context.Bands.Include(b => b.Members).FirstOrDefaultAsync(b => b.Id == id);
    }

    async Task<Band?> IBandRepository.GetBandByUserIdAsync(string id)
    {
        return await _context.Bands
            .Include(b => b.Members)
            .FirstOrDefaultAsync((band) => band.Members
                .Select(m => m.Id)
                .Contains(Guid.Parse(id)));
    }

    async Task IBandRepository.InsertBandAsync(Band band)
    {
        _context.Bands.Add(band);
        await _context.SaveChangesAsync();
    }

    async Task IBandRepository.UpdateBandAsync(Band band)
    {
        _context.Bands.Update(band);
        await _context.SaveChangesAsync();
    }

    async Task IBandRepository.DeleteBandAsync(Guid id)
    {
        var band = await _context.Bands
            .Include(b => b.Members)
            .FirstOrDefaultAsync(b => b.Id == id)
            ?? throw new KeyNotFoundException($"Band with ID {id} not found.");

        // Members and band-sent messages reference the band without a cascade rule, so they must be
        // detached first or the database rejects the delete. Events, merch, chats and follows cascade.
        band.Members.Clear();
        await _context.BandMessages
            .Where(m => m.BandId == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.BandId, (Guid?)null));

        _context.Bands.Remove(band);
        await _context.SaveChangesAsync();
    }

    async Task<Dictionary<Guid, BandSummary>> IBandRepository.GetBandSummariesAsync(IReadOnlyCollection<Guid> bandIds)
    {
        if (bandIds.Count == 0)
        {
            return [];
        }

        return await _context.Bands
            .Where(b => bandIds.Contains(b.Id))
            .Select(b => new BandSummary(
                b.Id,
                b.Name,
                b.Members.Count,
                b.Members.Count(m => m.Role == Roles.BandAdmin || m.Role == Roles.Admin)))
            .ToDictionaryAsync(s => s.Id);
    }

    async Task<List<RegisteredBandInfo>> IBandRepository.GetRecommendationCandidatesAsync(
        IReadOnlyCollection<Guid> excludedBandIds, DateTime eventsUntil, int take, CancellationToken cancellationToken)
    {
        var excluded = excludedBandIds.ToList();
        var bands = _context.Bands
            .Where(band => !excluded.Contains(band.Id))
            .OrderByDescending(band => band.CreatedAt)
            .Take(take);

        return await ToRegisteredBandInfo(bands, eventsUntil).ToListAsync(cancellationToken);
    }

    async Task<List<RegisteredBandInfo>> IBandRepository.GetRecommendationCandidatesByIdsAsync(
        IReadOnlyCollection<Guid> bandIds, DateTime eventsUntil, CancellationToken cancellationToken)
    {
        var ids = bandIds.ToList();
        return await ToRegisteredBandInfo(_context.Bands.Where(band => ids.Contains(band.Id)), eventsUntil).ToListAsync(cancellationToken);
    }

    async Task<Dictionary<Guid, byte[]>> IBandRepository.GetCoverImagesAsync(IReadOnlyCollection<Guid> bandIds, CancellationToken cancellationToken)
    {
        var ids = bandIds.ToList();
        return await _context.Bands
            .AsNoTracking()
            .Where(band => ids.Contains(band.Id) && band.CoverImage != null)
            .Select(band => new { band.Id, band.CoverImage })
            .ToDictionaryAsync(band => band.Id, band => band.CoverImage!, cancellationToken);
    }

    async Task<BandMembershipInfo?> IBandRepository.GetMembershipInfoAsync(Guid bandId, Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Bands
            .AsNoTracking()
            .Where(band => band.Id == bandId)
            .Select(band => new BandMembershipInfo(band.Name, band.Genre, band.Members.Any(member => member.Id == userId)))
            .FirstOrDefaultAsync(cancellationToken);
    }

    async Task<List<Band>> IBandRepository.GetBandsForIndexingAsync(bool includeIndexed, CancellationToken cancellationToken)
    {
        var indexedBandIds = _context.ArtistEmbeddings.Where(a => a.BandId != null).Select(a => a.BandId!.Value);

        return await _context.Bands
            .AsNoTracking()
            .Where(band => includeIndexed || !indexedBandIds.Contains(band.Id))
            .Select(band => new Band
            {
                Id = band.Id,
                Name = band.Name,
                Genre = band.Genre,
                Description = band.Description,
                City = band.City,
                Country = band.Country,
                CreatedAt = band.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<RegisteredBandInfo> ToRegisteredBandInfo(IQueryable<Band> bands, DateTime eventsUntil)
    {
        var now = DateTime.UtcNow;

        return bands
            .AsNoTracking()
            .Select(band => new RegisteredBandInfo(
                band.Id,
                band.Name,
                band.Genre,
                band.Description,
                band.City,
                band.Country,
                band.CreatedAt,
                band.SpotifyId,
                band.Events
                    .Where(e => !e.IsCancelled && e.EventDate >= now && e.EventDate <= eventsUntil)
                    .OrderBy(e => e.EventDate)
                    .Select(e => new UpcomingEvent(e.EventDate, e.City, e.Country))
                    .FirstOrDefault()));
    }
}
