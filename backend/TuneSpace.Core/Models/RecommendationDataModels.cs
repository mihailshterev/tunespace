namespace TuneSpace.Core.Models;

/// <summary>
/// A registered band as the recommender reads it: the profile fields it scores on and its next show, if any.
/// </summary>
public sealed record RegisteredBandInfo(
    Guid Id,
    string Name,
    string Genre,
    string? Description,
    string? City,
    string? Country,
    DateTime CreatedAt,
    string? SpotifyId,
    UpcomingEvent? NextEvent);

public sealed record UpcomingEvent(DateTime Date, string? City, string? Country);

/// <summary>
/// The name and genres of a band a user follows.
/// </summary>
public sealed record FollowedBandInfo(Guid BandId, string Name, string Genre);

/// <summary>
/// A band follow reduced to the two IDs collaborative filtering works with.
/// </summary>
public sealed record FollowPair(Guid UserId, Guid BandId);

/// <summary>
/// An artist a user reacted positively to when it was recommended.
/// </summary>
public sealed record LikedArtist(Guid UserId, string BandName, List<string> Genres);

/// <summary>
/// The parts of a stored recommendation context that audience insights aggregate.
/// </summary>
public sealed record ListenerProfile(Guid UserId, List<string> Genres, string? Location);

/// <summary>
/// A band's name and genre, and whether a given user is one of its members.
/// </summary>
public sealed record BandMembershipInfo(string Name, string Genre, bool IsMember);
