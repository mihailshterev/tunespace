using TuneSpace.Core.Entities;
using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IRepositories;

/// <summary>
/// Stores recommendation impressions (one row per artist shown to a user) and the feedback given on them.
/// </summary>
public interface IRecommendationFeedbackRepository
{
    /// <summary>
    /// Saves impressions for a list of recommendations shown to a user.
    /// </summary>
    Task InsertRangeAsync(IEnumerable<RecommendationFeedback> impressions);

    /// <summary>
    /// Adds an impression; it's saved by <c>IUnitOfWork.SaveChangesAsync</c>.
    /// </summary>
    void Add(RecommendationFeedback impression);

    /// <summary>
    /// Artist names shown to the user since <paramref name="since"/>, with when each row was recorded.
    /// </summary>
    Task<List<(string BandName, DateTime RecommendedAt)>> GetRecommendedSinceAsync(Guid userId, DateTime since);

    /// <summary>
    /// The user's most recent impression of an artist (case-insensitive name match), tracked so changes are saved by
    /// <c>IUnitOfWork.SaveChangesAsync</c>.
    /// </summary>
    Task<RecommendationFeedback?> GetLatestImpressionAsync(Guid userId, string bandName, DateTime since);

    /// <summary>
    /// Read-only feedback the user gave since <paramref name="since"/>.
    /// </summary>
    Task<List<RecommendationFeedback>> GetFeedbackGivenSinceAsync(Guid userId, DateTime since, CancellationToken cancellationToken = default);

    /// <summary>
    /// Read-only impressions recorded since <paramref name="since"/> that received feedback.
    /// </summary>
    Task<List<RecommendationFeedback>> GetAnsweredImpressionsSinceAsync(Guid userId, DateTime since);

    /// <summary>
    /// Deletes impressions recorded before <paramref name="before"/> that never received feedback.
    /// </summary>
    Task<int> DeleteUnansweredBeforeAsync(Guid userId, DateTime before);

    /// <summary>
    /// Distinct names of artists the user liked since <paramref name="since"/>.
    /// </summary>
    Task<List<string>> GetLikedBandNamesAsync(Guid userId, DateTime since, CancellationToken cancellationToken = default);

    /// <summary>
    /// Likes by other users of any of <paramref name="lowerCaseNames"/> since <paramref name="since"/>, with the name
    /// lower-cased.
    /// </summary>
    Task<List<(Guid UserId, string LowerCaseName)>> GetLikesOfArtistsByOthersAsync(
        Guid excludedUserId, IReadOnlyCollection<string> lowerCaseNames, DateTime since, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every like given by <paramref name="userIds"/> since <paramref name="since"/>.
    /// </summary>
    Task<List<LikedArtist>> GetLikesByUsersAsync(IReadOnlyCollection<Guid> userIds, DateTime since, CancellationToken cancellationToken = default);

    /// <summary>
    /// How often a band was recommended since <paramref name="since"/>, matched by ID or name, and how many of those
    /// impressions got a like or a follow.
    /// </summary>
    Task<(int Shown, int Positive)> GetReactionStatsAsync(string bandId, string bandName, DateTime since, CancellationToken cancellationToken = default);
}
