using System.ComponentModel.DataAnnotations;

namespace TuneSpace.Core.DTOs.Requests.MusicDiscovery;

/// <summary>
/// Explicit preferences for music discovery. Works with or without a connected Spotify or Last.fm account.
/// </summary>
public record UserPreferencesRequest(
    [Required]
    List<string> Genres,
    string? Location,
    List<string>? PreferredArtists = null,
    int? MaxRecommendations = 30,
    [property: Range(0.0, 1.0)]
    double? Adventurousness = null,
    bool IncludeKnownArtists = false,
    bool UseLocation = true
);
