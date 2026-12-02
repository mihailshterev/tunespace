using Microsoft.Extensions.Logging;
using TuneSpace.Core.Common;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Exceptions;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Core.Interfaces.IRepositories;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class TasteProfileService(
    IUserRepository userRepository,
    IBandFollowRepository bandFollowRepository,
    IRecommendationFeedbackRepository feedbackRepository,
    IGenreEvolutionRepository genreEvolutionRepository,
    IDynamicScoringWeightsRepository weightsRepository,
    ISpotifyService spotifyService,
    ILastFmClient lastFmClient,
    ILogger<TasteProfileService> logger) : ITasteProfileService
{
    private readonly IUserRepository _userRepository = userRepository;
    private readonly IBandFollowRepository _bandFollowRepository = bandFollowRepository;
    private readonly IRecommendationFeedbackRepository _feedbackRepository = feedbackRepository;
    private readonly IGenreEvolutionRepository _genreEvolutionRepository = genreEvolutionRepository;
    private readonly IDynamicScoringWeightsRepository _weightsRepository = weightsRepository;
    private readonly ISpotifyService _spotifyService = spotifyService;
    private readonly ILastFmClient _lastFmClient = lastFmClient;
    private readonly ILogger<TasteProfileService> _logger = logger;

    private const int GenreTagsPerSeed = 3;
    private const int SeedsToTag = 8;

    async Task<TasteProfile> ITasteProfileService.BuildAsync(Guid userId, string? spotifyAccessToken, RecommendationRequest request, CancellationToken cancellationToken)
    {
        var profile = new TasteProfile
        {
            UserId = userId,
            Location = ParsedLocation.Parse(request.Location)
        };

        AddExplicitPreferences(profile, request);

        if (!string.IsNullOrEmpty(spotifyAccessToken))
        {
            await AddSpotifyAsync(profile, spotifyAccessToken);
        }

        if (_lastFmClient.IsEnabled && await _userRepository.GetLastFmUsernameAsync(userId) is { Length: > 0 } lastFmUsername)
        {
            await AddLastFmAsync(profile, lastFmUsername);
        }

        await AddFollowedBandsAsync(profile, userId, cancellationToken);
        await AddFeedbackHistoryAsync(profile, userId, cancellationToken);
        await AddGenresForUntaggedSeedsAsync(profile);
        await ApplyLearnedGenrePreferencesAsync(profile, userId, cancellationToken);

        var weights = await _weightsRepository.GetByUserIdAsync(userId);
        profile.Adventurousness = Math.Clamp(request.Adventurousness ?? weights?.Adventurousness ?? 0.5, 0, 1);

        profile.Normalize();
        return profile;
    }

    bool ITasteProfileService.IsLastFmAvailable => _lastFmClient.IsEnabled;

    async Task<string?> ITasteProfileService.LinkLastFmAsync(Guid userId, string username)
    {
        if (!_lastFmClient.IsEnabled)
        {
            throw new LastFmUnavailableException("Last.fm is switched off.");
        }

        var canonical = await _lastFmClient.GetUsernameAsync(username.Trim());
        if (canonical is null)
        {
            return null;
        }

        if (!await _userRepository.SetLastFmUsernameAsync(userId, canonical))
        {
            throw new InvalidOperationException("User not found.");
        }

        return canonical;
    }

    async Task ITasteProfileService.UnlinkLastFmAsync(Guid userId)
    {
        await _userRepository.SetLastFmUsernameAsync(userId, null);
    }

    async Task<string?> ITasteProfileService.GetLastFmUsernameAsync(Guid userId)
    {
        return await _userRepository.GetLastFmUsernameAsync(userId);
    }

    private static void AddExplicitPreferences(TasteProfile profile, RecommendationRequest request)
    {
        foreach (var genre in request.Genres)
        {
            profile.AddGenre(genre, 1.5);
        }

        foreach (var artist in request.PreferredArtists)
        {
            profile.AddSeed(artist, 1.0, TasteProfile.PreferencesSource);
        }

        if (request.Genres.Count > 0)
        {
            profile.Sources.Add(TasteProfile.PreferencesSource);
        }
    }

    private async Task AddSpotifyAsync(TasteProfile profile, string accessToken)
    {
        try
        {
            var topArtists = await _spotifyService.GetUserTopArtistsAsync(accessToken, "medium_term", 50);
            for (var rank = 0; rank < topArtists.Count; rank++)
            {
                var weight = RankWeight(rank, topArtists.Count);
                profile.AddSeed(topArtists[rank].Name, weight, TasteProfile.SpotifySource);
                foreach (var genre in topArtists[rank].Genres)
                {
                    profile.AddGenre(genre, weight);
                }
            }

            foreach (var artist in await _spotifyService.GetUserFollowedArtistsAsync(accessToken))
            {
                profile.AddSeed(artist.Name, 0.5, TasteProfile.SpotifySource);
                foreach (var genre in artist.Genres)
                {
                    profile.AddGenre(genre, 0.5);
                }
            }

            foreach (var track in await _spotifyService.GetUserRecentlyPlayedTracksAsync(accessToken))
            {
                profile.AddSeed(track.ArtistName, 0.1, TasteProfile.SpotifySource);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read Spotify listening data for the taste profile");
        }
    }

    private async Task AddLastFmAsync(TasteProfile profile, string username)
    {
        try
        {
            var topArtists = await _lastFmClient.GetUserTopArtistsAsync(username, "6month", 50);
            for (var rank = 0; rank < topArtists.Count; rank++)
            {
                profile.AddSeed(topArtists[rank].Name, RankWeight(rank, topArtists.Count), TasteProfile.LastFmSource);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not read Last.fm listening data for the taste profile");
        }
    }

    private async Task AddFollowedBandsAsync(TasteProfile profile, Guid userId, CancellationToken cancellationToken)
    {
        var followedBands = await _bandFollowRepository.GetFollowedBandInfoAsync(userId, cancellationToken);

        foreach (var band in followedBands)
        {
            profile.FollowedBandIds.Add(band.BandId);
            profile.AddSeed(band.Name, 0.8, TasteProfile.TuneSpaceSource);
            foreach (var genre in band.Genre.Split(','))
            {
                profile.AddGenre(genre, 0.8);
            }
        }
    }

    private async Task AddFeedbackHistoryAsync(TasteProfile profile, Guid userId, CancellationToken cancellationToken)
    {
        var feedback = await _feedbackRepository.GetFeedbackGivenSinceAsync(userId, DateTime.UtcNow.AddDays(-180), cancellationToken);

        foreach (var item in feedback)
        {
            if (item.FeedbackType == FeedbackType.Negative)
            {
                profile.DislikedArtistNames.Add(MusicTextNormalizer.NormalizeArtistName(item.BandName));
            }
            else if (item.FeedbackType == FeedbackType.Positive || item.CalculatedSuccess >= 0.6)
            {
                profile.AddSeed(item.BandName, 0.5, TasteProfile.TuneSpaceSource);
                foreach (var genre in item.RecommendedGenres)
                {
                    profile.AddGenre(genre, 0.3);
                }
            }
        }
    }

    /// <summary>
    /// Last.fm and explicit seeds come without genres; borrow the top tags of the strongest ones.
    /// </summary>
    private async Task AddGenresForUntaggedSeedsAsync(TasteProfile profile)
    {
        if (!_lastFmClient.IsEnabled || profile.GenreWeights.Count >= 10)
        {
            return;
        }

        foreach (var seed in profile.TopSeeds(SeedsToTag))
        {
            try
            {
                var data = await _lastFmClient.GetBandDataAsync(seed.Name);
                foreach (var genre in MusicTextNormalizer.NormalizeGenres(data.Genres).Take(GenreTagsPerSeed))
                {
                    profile.AddGenre(genre, seed.Weight * 0.5);
                }
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Could not read Last.fm tags for a seed artist");
            }
        }
    }

    /// <summary>
    /// Genres the user reacted to are boosted or dampened according to their learned preference.
    /// </summary>
    private async Task ApplyLearnedGenrePreferencesAsync(TasteProfile profile, Guid userId, CancellationToken cancellationToken)
    {
        var evolutions = await _genreEvolutionRepository.GetByUserIdAsync(userId, cancellationToken);

        foreach (var evolution in evolutions)
        {
            var genre = MusicTextNormalizer.NormalizeGenre(evolution.Genre);
            if (genre is null)
            {
                continue;
            }

            if (evolution.CurrentPreference > 0)
            {
                profile.AddGenre(genre, evolution.CurrentPreference * 0.5);
            }
            else if (evolution.CurrentPreference < 0 && profile.GenreWeights.TryGetValue(genre, out var weight))
            {
                profile.GenreWeights[genre] = weight * 0.5;
            }
        }
    }

    /// <summary>
    /// 1 for the top-ranked item, decreasing linearly to 0.3 for the last.
    /// </summary>
    private static double RankWeight(int rank, int count)
    {
        return count <= 1 ? 1.0 : 1.0 - (0.7 * rank / (count - 1));
    }
}
