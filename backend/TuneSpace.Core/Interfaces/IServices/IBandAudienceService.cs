using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IServices;

/// <summary>
/// Shows a band who its music reaches and could reach, using the recommender's data in reverse.
/// Only aggregated counts are returned, and groups too small to hide an individual are left out.
/// </summary>
public interface IBandAudienceService
{
    /// <summary>
    /// Returns null when the band doesn't exist or the user is neither a member nor an administrator.
    /// </summary>
    Task<AudienceInsights?> GetInsightsAsync(Guid bandId, Guid userId, bool isAdmin, CancellationToken cancellationToken = default);
}
