using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using TuneSpace.Core.Common;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Infrastructure.Repositories;

internal class ArtistEmbeddingRepository(TuneSpaceDbContext context) : IArtistEmbeddingRepository
{
    private readonly TuneSpaceDbContext _context = context;

    async Task<ArtistEmbedding?> IArtistEmbeddingRepository.GetByArtistNameAsync(string artistName)
    {
        var pattern = LikePattern.Escape(artistName);
        return await _context.ArtistEmbeddings
            .FirstOrDefaultAsync(a => EF.Functions.ILike(a.ArtistName, pattern, LikePattern.EscapeCharacter));
    }

    async Task<ArtistEmbedding?> IArtistEmbeddingRepository.GetByBandIdAsync(Guid bandId)
    {
        return await _context.ArtistEmbeddings.FirstOrDefaultAsync(a => a.BandId == bandId);
    }

    async Task<List<(ArtistEmbedding Artist, double Distance)>> IArtistEmbeddingRepository.FindNearestAsync(Vector queryEmbedding, string embeddingModel, int limit)
    {
        var results = await _context.ArtistEmbeddings
            .Where(a => a.Embedding != null && a.EmbeddingModel == embeddingModel)
            .Select(a => new { Artist = a, Distance = a.Embedding!.CosineDistance(queryEmbedding) })
            .OrderBy(x => x.Distance)
            .Take(limit)
            .ToListAsync();

        return [.. results.Select(x => (x.Artist, x.Distance))];
    }

    async Task<List<ArtistEmbedding>> IArtistEmbeddingRepository.GetWithoutEmbeddingAsync(string embeddingModel, int take)
    {
        return await _context.ArtistEmbeddings
            .Where(a => a.Embedding == null || a.EmbeddingModel != embeddingModel)
            .OrderBy(a => a.CreatedAt)
            .Take(take)
            .ToListAsync();
    }

    async Task IArtistEmbeddingRepository.CreateAsync(ArtistEmbedding artistEmbedding)
    {
        artistEmbedding.CreatedAt = DateTime.UtcNow;
        artistEmbedding.UpdatedAt = DateTime.UtcNow;
        _context.ArtistEmbeddings.Add(artistEmbedding);
        await _context.SaveChangesAsync();
    }

    async Task IArtistEmbeddingRepository.SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    async Task<int> IArtistEmbeddingRepository.GetCountAsync()
    {
        return await _context.ArtistEmbeddings.CountAsync();
    }
}
