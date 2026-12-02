using Microsoft.EntityFrameworkCore;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Infrastructure.Repositories;

internal class GenreEvolutionRepository(TuneSpaceDbContext context) : IGenreEvolutionRepository
{
    private readonly TuneSpaceDbContext _context = context;

    async Task<List<GenreEvolution>> IGenreEvolutionRepository.GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.GenreEvolutions
            .AsNoTracking()
            .Where(evolution => evolution.UserId == userId)
            .ToListAsync(cancellationToken);
    }

    async Task<GenreEvolution?> IGenreEvolutionRepository.GetAsync(Guid userId, string genre)
    {
        return await _context.GenreEvolutions.FirstOrDefaultAsync(evolution => evolution.UserId == userId && evolution.Genre == genre);
    }

    void IGenreEvolutionRepository.Add(GenreEvolution evolution)
    {
        _context.GenreEvolutions.Add(evolution);
    }
}
