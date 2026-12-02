using TuneSpace.Core.Entities;

namespace TuneSpace.Core.Interfaces.IRepositories;

/// <summary>
/// Stores how each user's preference for a genre develops with their feedback.
/// </summary>
public interface IGenreEvolutionRepository
{
    /// <summary>
    /// All of the user's genre preferences, read-only.
    /// </summary>
    Task<List<GenreEvolution>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// The user's preference for one genre, tracked so changes are saved by <c>IUnitOfWork.SaveChangesAsync</c>.
    /// </summary>
    Task<GenreEvolution?> GetAsync(Guid userId, string genre);

    /// <summary>
    /// Adds a preference; it's saved by <c>IUnitOfWork.SaveChangesAsync</c>.
    /// </summary>
    void Add(GenreEvolution evolution);
}
