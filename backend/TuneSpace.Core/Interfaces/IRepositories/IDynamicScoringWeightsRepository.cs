using TuneSpace.Core.Entities;

namespace TuneSpace.Core.Interfaces.IRepositories;

/// <summary>
/// Stores each user's learned recommendation weights and adventurousness.
/// </summary>
public interface IDynamicScoringWeightsRepository
{
    /// <summary>
    /// Returns the user's weights, tracked so changes are saved by <c>IUnitOfWork.SaveChangesAsync</c>.
    /// </summary>
    Task<DynamicScoringWeights?> GetByUserIdAsync(Guid userId);

    Task InsertAsync(DynamicScoringWeights weights);
}
