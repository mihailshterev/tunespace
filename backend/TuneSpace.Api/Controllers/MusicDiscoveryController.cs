using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TuneSpace.Api.Extensions;
using TuneSpace.Core.Common;
using TuneSpace.Core.DTOs.Requests.MusicDiscovery;
using TuneSpace.Core.DTOs.Responses.MusicDiscovery;
using TuneSpace.Core.Enums;
using TuneSpace.Core.Exceptions;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class MusicDiscoveryController(
    IMusicDiscoveryService musicDiscoveryService,
    ITasteProfileService tasteProfileService,
    IAdaptiveLearningService adaptiveLearningService,
    IBandAudienceService bandAudienceService,
    IUserLocationService userLocationService,
    ILogger<MusicDiscoveryController> logger) : ControllerBase
{
    private readonly IMusicDiscoveryService _musicDiscoveryService = musicDiscoveryService;
    private readonly ITasteProfileService _tasteProfileService = tasteProfileService;
    private readonly IAdaptiveLearningService _adaptiveLearningService = adaptiveLearningService;
    private readonly IBandAudienceService _bandAudienceService = bandAudienceService;
    private readonly IUserLocationService _userLocationService = userLocationService;
    private readonly ILogger<MusicDiscoveryController> _logger = logger;

    /// <summary>
    /// Recommendations scored and ranked without the language model (fast).
    /// </summary>
    [HttpGet("recommendations")]
    public Task<IActionResult> GetRecommendations(
        [FromQuery] string? genres,
        [FromQuery] string? location = null,
        [FromQuery] double? adventurousness = null,
        [FromQuery] bool includeKnown = false,
        [FromQuery] bool useLocation = true,
        CancellationToken cancellationToken = default)
    {
        return RecommendAsync(SplitGenres(genres), [], useLocation, location, adventurousness, includeKnown, null, useAI: false, cancellationToken);
    }

    /// <summary>
    /// Recommendations reranked and explained by the language model, which may also add a few verified picks.
    /// </summary>
    [HttpGet("recommendations/enhanced")]
    public Task<IActionResult> GetEnhancedRecommendations(
        [FromQuery] string? genres,
        [FromQuery] string? location = null,
        [FromQuery] double? adventurousness = null,
        [FromQuery] bool includeKnown = false,
        [FromQuery] bool useLocation = true,
        CancellationToken cancellationToken = default)
    {
        return RecommendAsync(SplitGenres(genres), [], useLocation, location, adventurousness, includeKnown, null, useAI: true, cancellationToken);
    }

    [HttpPost("recommendations/preferences")]
    public Task<IActionResult> GetRecommendationsByPreferences([FromBody] UserPreferencesRequest request, CancellationToken cancellationToken)
    {
        return RecommendAsync(request.Genres, request.PreferredArtists ?? [], request.UseLocation, request.Location, request.Adventurousness,
            request.IncludeKnownArtists, request.MaxRecommendations, useAI: false, cancellationToken);
    }

    [HttpPost("recommendations/enhanced/preferences")]
    public Task<IActionResult> GetEnhancedRecommendationsByPreferences([FromBody] UserPreferencesRequest request, CancellationToken cancellationToken)
    {
        return RecommendAsync(request.Genres, request.PreferredArtists ?? [], request.UseLocation, request.Location, request.Adventurousness,
            request.IncludeKnownArtists, request.MaxRecommendations, useAI: true, cancellationToken);
    }

    [HttpPost("feedback")]
    public async Task<IActionResult> TrackRecommendationFeedback([FromBody] RecommendationFeedbackRequest request)
    {
        var userId = User.GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized("User ID is required");
        }

        try
        {
            var interaction = new RecommendationInteraction(request.ArtistName, request.InteractionType, request.Rating, request.Genres ?? []);
            await _musicDiscoveryService.TrackInteractionsAsync(userId, [interaction]);

            return Ok(new RecommendationFeedbackResponse($"Tracked {request.InteractionType} feedback for {request.ArtistName}", true, DateTime.UtcNow));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error tracking recommendation feedback");
            return BadRequest(new RecommendationFeedbackResponse("Failed to track recommendation feedback", false, DateTime.UtcNow));
        }
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings()
    {
        var userId = User.GetUserId();
        var weights = await _adaptiveLearningService.GetUserScoringWeightsAsync(userId);
        var lastFm = await _tasteProfileService.GetLastFmUsernameAsync(userId);

        return Ok(new DiscoverySettingsResponse(weights.Adventurousness, weights.AdventurousnessSetByUser, lastFm, _tasteProfileService.IsLastFmAvailable));
    }

    [HttpPut("settings/adventurousness")]
    public async Task<IActionResult> SetAdventurousness([FromBody] AdventurousnessRequest request)
    {
        await _adaptiveLearningService.SetAdventurousnessAsync(User.GetUserId(), request.Adventurousness);
        return NoContent();
    }

    /// <summary>
    /// Links a public Last.fm account whose listening history feeds the recommendations.
    /// </summary>
    [HttpPut("settings/lastfm")]
    public async Task<IActionResult> LinkLastFm([FromBody] LinkLastFmRequest request)
    {
        try
        {
            var username = await _tasteProfileService.LinkLastFmAsync(User.GetUserId(), request.Username);
            return username is null
                ? NotFound("No Last.fm user with that name.")
                : Ok(new { lastFmUsername = username });
        }
        catch (LastFmUnavailableException e)
        {
            _logger.LogWarning(e, "Last.fm refused the API key while linking an account");
            return StatusCode((int)HttpStatusCode.ServiceUnavailable,
                "Linking Last.fm isn't available: Last.fm now requires a Pro subscription for API access.");
        }
        catch (HttpRequestException e)
        {
            _logger.LogWarning(e, "Last.fm lookup failed while linking an account");
            return StatusCode((int)HttpStatusCode.BadGateway, "Last.fm is unavailable. Try again later.");
        }
    }

    [HttpDelete("settings/lastfm")]
    public async Task<IActionResult> UnlinkLastFm()
    {
        await _tasteProfileService.UnlinkLastFmAsync(User.GetUserId());
        return NoContent();
    }

    /// <summary>
    /// Anonymous, aggregated insights for band members about who their music reaches.
    /// </summary>
    [HttpGet("bands/{bandId:guid}/audience")]
    public async Task<IActionResult> GetBandAudience(Guid bandId, CancellationToken cancellationToken)
    {
        var insights = await _bandAudienceService.GetInsightsAsync(bandId, User.GetUserId(), User.IsInRole(nameof(Roles.Admin)), cancellationToken);
        return insights is null ? NotFound() : Ok(insights);
    }

    private async Task<IActionResult> RecommendAsync(
        IReadOnlyList<string> genres,
        IReadOnlyList<string> preferredArtists,
        bool useLocation,
        string? location,
        double? adventurousness,
        bool includeKnown,
        int? maxResults,
        bool useAI,
        CancellationToken cancellationToken)
    {
        var userId = User.GetUserId();
        if (userId == Guid.Empty)
        {
            return Unauthorized("User ID is required");
        }

        if (adventurousness is < 0 or > 1)
        {
            return BadRequest("Adventurousness must be between 0 and 1.");
        }

        try
        {
            var accessToken = Request.Cookies["SpotifyAccessToken"];
            var finalLocation = !useLocation
                ? null
                : string.IsNullOrWhiteSpace(location) ? await DetermineUserLocationAsync() : location;

            var request = new RecommendationRequest
            {
                Genres = genres,
                PreferredArtists = preferredArtists,
                Location = finalLocation,
                Adventurousness = adventurousness,
                IncludeKnownArtists = includeKnown,
                MaxResults = maxResults is > 0 ? maxResults.Value : MusicDiscoveryConstants.DefaultRecommendations,
                UseAI = useAI
            };

            var result = await _musicDiscoveryService.GetRecommendationsAsync(userId, accessToken, request, cancellationToken);
            var hasSpotify = !string.IsNullOrEmpty(accessToken);

            var items = result.Recommendations.Select(band => new RecommendationItemResponse(
                band.Id,
                band.Name,
                band.Description,
                band.Genres,
                band.Location,
                band.Listeners,
                band.ImageUrl,
                band.Id is not null && result.CoverImages.TryGetValue(band.Id, out var cover) ? cover : band.CoverImage,
                band.ExternalUrl,
                band.ExternalUrls,
                band.IsRegistered,
                band.IsNewRelease,
                band.RelevanceScore,
                band.AIConfidence ?? band.RelevanceScore,
                band.Sources,
                band.Reasons,
                band.NextEventDate,
                band.NextEventLocation,
                band.AIConfidence.HasValue)).ToList();

            var message = result.ProfileSources.Count == 0
                ? "Pick some genres or link Spotify or Last.fm for more personal recommendations"
                : $"Based on {string.Join(", ", result.ProfileSources)}";

            return Ok(new RecommendationsResponse(
                message,
                hasSpotify,
                result.UsedAI,
                result.ProfileSources,
                result.Adventurousness,
                result.Location,
                items.Count,
                DateTime.UtcNow,
                items));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return StatusCode(499);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Error fetching recommendations");
            return BadRequest("Could not load recommendations right now.");
        }
    }

    private static List<string> SplitGenres(string? genres)
    {
        return string.IsNullOrWhiteSpace(genres)
            ? []
            : [.. genres.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
    }

    private async Task<string?> DetermineUserLocationAsync()
    {
        try
        {
            var ipAddress = GetClientIpAddress();

            if (!string.IsNullOrEmpty(ipAddress))
            {
                var locationResponse = await _userLocationService.DetectLocationByIpAsync(ipAddress);
                if (locationResponse != null)
                {
                    return $"{locationResponse.City}, {locationResponse.Country}";
                }
            }

            var defaultLocation = _userLocationService.GetDefaultLocation();
            return $"{defaultLocation.City}, {defaultLocation.Country}";
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to determine user location, using default");
            var defaultLocation = _userLocationService.GetDefaultLocation();
            return $"{defaultLocation.City}, {defaultLocation.Country}";
        }
    }

    private string? GetClientIpAddress()
    {
        var forwardedFor = Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            var ip = forwardedFor.Split(',').FirstOrDefault()?.Trim();
            if (!string.IsNullOrEmpty(ip) && IPAddress.TryParse(ip, out _))
            {
                return ip;
            }
        }

        var realIp = Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp) && IPAddress.TryParse(realIp, out _))
        {
            return realIp;
        }

        var remoteIp = Request.HttpContext.Connection.RemoteIpAddress?.ToString();
        return !string.IsNullOrEmpty(remoteIp) && remoteIp != "::1" && remoteIp != "127.0.0.1" ? remoteIp : null;
    }
}
