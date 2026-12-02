using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TuneSpace.Core.Common;
using TuneSpace.Core.Entities;
using TuneSpace.Core.Exceptions;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class TasteProfileService(
    TuneSpaceDbContext dbContext,
    ISpotifyService spotifyService,
    ILastFmClient lastFmClient,
    ILogger<TasteProfileService> logger) : ITasteProfileService
{
    private readonly TuneSpaceDbContext _dbContext = dbContext;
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

        // Last.fm is off by default (API is Pro-only since 1 Dec 2026, see LastFmOptions.Enabled).
        var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (_lastFmClient.IsEnabled && !string.IsNullOrWhiteSpace(user?.LastFmUsername))
        {
            await AddLastFmAsync(profile, user.LastFmUsername);
        }

        await AddFollowedBandsAsync(profile, userId, cancellationToken);
        await AddFeedbackHistoryAsync(profile, userId, cancellationToken);
        await AddGenresForUntaggedSeedsAsync(profile);
        await ApplyLearnedGenrePreferencesAsync(profile, userId, cancellationToken);

        var weights = await _dbContext.DynamicScoringWeights.AsNoTracking().FirstOrDefaultAsync(w => w.UserId == userId, cancellationToken);
        profile.Adventurousness = Math.Clamp(request.Adventurousness ?? weights?.Adventurousness ?? 0.5, 0, 1);

        profile.Normalize();
        return profile;
    }

    bool ITasteProfileService.IsLastFmAvailable => _lastFmClient.IsEnabled;

    async Task<string?> ITasteProfileService.LinkLastFmAsync(Guid userId, string username)
    {
        // Last.fm is off by default (API is Pro-only since 1 Dec 2026, see LastFmOptions.Enabled).
        if (!_lastFmClient.IsEnabled)
        {
            throw new LastFmUnavailableException("Last.fm is switched off.");
        }

        var canonical = await _lastFmClient.GetUsernameAsync(username.Trim());
        if (canonical is null)
        {
            return null;
        }

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new InvalidOperationException("User not found.");

        user.LastFmUsername = canonical;
        await _dbContext.SaveChangesAsync();
        return canonical;
    }

    async Task ITasteProfileService.UnlinkLastFmAsync(Guid userId)
    {
        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is not null)
        {
            user.LastFmUsername = null;
            await _dbContext.SaveChangesAsync();
        }
    }

    async Task<string?> ITasteProfileService.GetLastFmUsernameAsync(Guid userId)
    {
        return await _dbContext.Users.Where(u => u.Id == userId).Select(u => u.LastFmUsername).FirstOrDefaultAsync();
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
        var followedBands = await _dbContext.BandFollows
            .AsNoTracking()
            .Where(follow => follow.UserId == userId)
            .Select(follow => new { follow.BandId, follow.Band.Name, follow.Band.Genre })
            .ToListAsync(cancellationToken);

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
        var since = DateTime.UtcNow.AddDays(-180);
        var feedback = await _dbContext.RecommendationFeedbacks
            .AsNoTracking()
            .Where(f => f.UserId == userId && f.FeedbackAt != null && f.FeedbackAt > since)
            .Select(f => new { f.BandName, f.FeedbackType, f.CalculatedSuccess, f.RecommendedGenres })
            .ToListAsync(cancellationToken);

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
        // Last.fm is off by default (API is Pro-only since 1 Dec 2026, see LastFmOptions.Enabled).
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
        var evolutions = await _dbContext.GenreEvolutions
            .AsNoTracking()
            .Where(evolution => evolution.UserId == userId)
            .Select(evolution => new { evolution.Genre, evolution.CurrentPreference })
            .ToListAsync(cancellationToken);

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
