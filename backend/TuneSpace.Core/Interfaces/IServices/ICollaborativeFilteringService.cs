using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// Collaborative filtering over TuneSpace's own data: bands that fans of the user's bands also follow, and artists
/// that people who liked the same recommendations also liked. Works without any external account.
/// </summary>
public interface ICollaborativeFilteringService
{
    Task<List<BandModel>> GetRecommendationsAsync(TasteProfile profile, int limit, CancellationToken cancellationToken = default);
}
