using System.ComponentModel.DataAnnotations;

namespace TuneSpace.Core.DTOs.Requests.MusicDiscovery;

/// <summary>
/// A reaction to a recommendation. InteractionType is one of: like, dislike, not_interested, rating (with Rating 1-5),
/// click, play, follow, share, save.
/// </summary>
public record RecommendationFeedbackRequest(
    [Required]
    string ArtistName,
    [Required]
    string InteractionType,
    double Rating = 0.0,
    List<string>? Genres = null
);
