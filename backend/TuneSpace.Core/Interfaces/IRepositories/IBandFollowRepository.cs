using TuneSpace.Core.Entities;
using TuneSpace.Core.Models;

namespace TuneSpace.Core.Interfaces.IRepositories;

/// <summary>
/// Repository interface for managing follow relationships between users and bands
/// </summary>
public interface IBandFollowRepository
{
    /// <summary>
    /// Retrieves a specific band follow relationship
    /// </summary>
    /// <param name="userId">ID of the user who is following</param>
    /// <param name="bandId">ID of the band being followed</param>
    /// <returns>The band follow entity if found, null otherwise</returns>
    Task<BandFollow?> GetBandFollowAsync(Guid userId, Guid bandId);

    /// <summary>
    /// Gets all users following a specific band
    /// </summary>
    /// <param name="bandId">ID of the band whose followers to retrieve</param>
    /// <returns>List of users who follow the specified band</returns>
    Task<List<User>> GetBandFollowersAsync(Guid bandId);

    /// <summary>
    /// Gets all bands that a specific user is following
    /// </summary>
    /// <param name="userId">ID of the user whose following list to retrieve</param>
    /// <returns>List of bands being followed by the specified user</returns>
    Task<List<Band>> GetUserFollowedBandsAsync(Guid userId);

    /// <summary>
    /// Gets the count of followers for a specific band
    /// </summary>
    /// <param name="bandId">ID of the band whose follower count to retrieve</param>
    /// <returns>The number of followers</returns>
    Task<int> GetBandFollowerCountAsync(Guid bandId);

    /// <summary>
    /// Gets the count of bands that a specific user is following
    /// </summary>
    /// <param name="userId">ID of the user whose following count to retrieve</param>
    /// <returns>The number of bands being followed</returns>
    Task<int> GetUserFollowedBandsCountAsync(Guid userId);

    /// <summary>
    /// Checks if a user is following a specific band
    /// </summary>
    /// <param name="userId">ID of the potential follower</param>
    /// <param name="bandId">ID of the band potentially being followed</param>
    /// <returns>True if userId is following bandId, false otherwise</returns>
    Task<bool> IsFollowingBandAsync(Guid userId, Guid bandId);

    /// <summary>
    /// Creates a new band follow relationship
    /// </summary>
    /// <param name="bandFollow">The band follow entity to create</param>
    /// <returns>The created band follow entity with generated ID</returns>
    Task<BandFollow> InsertBandFollowAsync(BandFollow bandFollow);

    /// <summary>
    /// Removes a band follow relationship
    /// </summary>
    /// <param name="userId">ID of the follower to remove</param>
    /// <param name="bandId">ID of the band being followed</param>
    /// <returns>True if the relationship was found and removed, false otherwise</returns>
    Task<bool> DeleteBandFollowAsync(Guid userId, Guid bandId);

    /// <summary>
    /// The bands a user follows, with their names and genres.
    /// </summary>
    Task<List<FollowedBandInfo>> GetFollowedBandInfoAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// IDs of the users following a band.
    /// </summary>
    Task<List<Guid>> GetFollowerIdsAsync(Guid bandId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Follows of any of <paramref name="bandIds"/> by users other than <paramref name="excludedUserId"/>.
    /// </summary>
    Task<List<FollowPair>> GetFollowsOfBandsAsync(IReadOnlyCollection<Guid> bandIds, Guid excludedUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Every follow made by any of <paramref name="userIds"/>.
    /// </summary>
    Task<List<FollowPair>> GetFollowsByUsersAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    /// <summary>
    /// The bands, other than <paramref name="excludedBandId"/>, most followed by <paramref name="userIds"/>, keeping only
    /// bands at least <paramref name="minFollowers"/> of them follow.
    /// </summary>
    Task<List<NamedCount>> GetTopBandsFollowedByAsync(IReadOnlyCollection<Guid> userIds, Guid excludedBandId, int minFollowers, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// Distinct IDs of users following any band named in <paramref name="bandNames"/>, except <paramref name="excludedUserIds"/>.
    /// </summary>
    Task<List<Guid>> GetFollowerIdsOfBandsNamedAsync(IReadOnlyCollection<string> bandNames, IReadOnlyCollection<Guid> excludedUserIds, CancellationToken cancellationToken = default);
}
