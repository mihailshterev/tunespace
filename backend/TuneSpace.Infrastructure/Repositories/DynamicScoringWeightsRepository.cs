using Microsoft.EntityFrameworkCore;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Infrastructure.Repositories;

internal class DynamicScoringWeightsRepository(TuneSpaceDbContext context) : IDynamicScoringWeightsRepository
{
    private readonly TuneSpaceDbContext _context = context;

    async Task<DynamicScoringWeights?> IDynamicScoringWeightsRepository.GetByUserIdAsync(Guid userId)
    {
        return await _context.DynamicScoringWeights.FirstOrDefaultAsync(w => w.UserId == userId);
    }

    async Task IDynamicScoringWeightsRepository.InsertAsync(DynamicScoringWeights weights)
    {
        _context.DynamicScoringWeights.Add(weights);
        await _context.SaveChangesAsync();
    }
}
