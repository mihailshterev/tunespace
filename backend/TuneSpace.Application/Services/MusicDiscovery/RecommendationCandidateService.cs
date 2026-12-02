using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TuneSpace.Core.Common;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class RecommendationCandidateService(
    TuneSpaceDbContext dbContext,
    ILastFmClient lastFmClient,
    IMusicBrainzClient musicBrainzClient,
    IBandcampClient bandcampClient,
    ILogger<RecommendationCandidateService> logger) : IRecommendationCandidateService
{
    private readonly TuneSpaceDbContext _dbContext = dbContext;
    private readonly ILastFmClient _lastFmClient = lastFmClient;
    private readonly IMusicBrainzClient _musicBrainzClient = musicBrainzClient;
    private readonly IBandcampClient _bandcampClient = bandcampClient;
    private readonly ILogger<RecommendationCandidateService> _logger = logger;

    private const int MaxRegisteredBands = 500;
    private const int SimilarPerSeed = 40;
    private const int KeptSimilarPerSeed = 15;
    private static readonly TimeSpan EventHorizon = TimeSpan.FromDays(60);

    async Task<List<BandModel>> IRecommendationCandidateService.GetRegisteredBandsAsync(TasteProfile profile, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var horizon = now + EventHorizon;
        var followed = profile.FollowedBandIds.ToList();

        var bands = await _dbContext.Bands
            .AsNoTracking()
            .Where(band => !followed.Contains(band.Id))
            .OrderByDescending(band => band.CreatedAt)
            .Take(MaxRegisteredBands)
            .Select(band => new
            {
                band.Id,
                band.Name,
                band.Genre,
                band.Description,
                band.City,
                band.Country,
                band.CreatedAt,
                band.SpotifyId,
                NextEvent = band.Events
                    .Where(e => !e.IsCancelled && e.EventDate >= now && e.EventDate <= horizon)
                    .OrderBy(e => e.EventDate)
                    .Select(e => new { e.EventDate, e.City, e.Country })
                    .FirstOrDefault()
            })
            .ToListAsync(cancellationToken);

        return [.. bands.Select(band =>
        {
            var model = new BandModel
            {
                Id = band.Id.ToString(),
                Name = band.Name,
                Genres = MusicTextNormalizer.NormalizeGenres(band.Genre.Split(',')),
                Location = ParsedLocation.FromParts(band.City, band.Country).ToString(),
                Description = band.Description,
                IsRegistered = true,
                RegisteredAt = band.CreatedAt,
                NextEventDate = band.NextEvent?.EventDate,
                NextEventLocation = band.NextEvent is null ? null : ParsedLocation.FromParts(band.NextEvent.City, band.NextEvent.Country).ToString()
            };

            if (!string.IsNullOrEmpty(band.SpotifyId))
            {
                model.ExternalUrls["spotify"] = $"https://open.spotify.com/artist/{band.SpotifyId}";
            }

            model.AddSource(RecommendationSourceNames.TuneSpace);
            return model;
        })];
    }

    async Task<List<BandModel>> IRecommendationCandidateService.GetSimilarArtistsAsync(TasteProfile profile, CancellationToken cancellationToken)
    {
        // Last.fm is off by default (API is Pro-only since 1 Dec 2026, see LastFmOptions.Enabled).
        if (!_lastFmClient.IsEnabled)
        {
            return [];
        }

        var seedCount = 6 + (int)Math.Round(profile.Adventurousness * 4);
        var seeds = profile.TopSeeds(seedCount);
        var candidates = new Dictionary<string, BandModel>(StringComparer.Ordinal);

        using var throttle = new SemaphoreSlim(3);
        var lookups = seeds.Select(async seed =>
        {
            await throttle.WaitAsync(cancellationToken);
            try
            {
                return (Seed: seed, Matches: await _lastFmClient.GetSimilarArtistsAsync(seed.Name, SimilarPerSeed));
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Last.fm similar artists lookup failed");
                return (Seed: seed, Matches: new List<SimilarArtistMatch>());
            }
            finally
            {
                throttle.Release();
            }
        });

        foreach (var (seed, matches) in await Task.WhenAll(lookups))
        {
            foreach (var match in matches.OrderByDescending(m => m.Match).Take(KeptSimilarPerSeed))
            {
                var key = MusicTextNormalizer.NormalizeArtistName(match.Name);
                var weightedMatch = match.Match * seed.Weight;

                if (!candidates.TryGetValue(key, out var model))
                {
                    model = new BandModel { Name = match.Name };
                    model.AddSource(RecommendationSourceNames.SimilarArtists);
                    candidates[key] = model;
                }

                model.AddReason($"Similar to {seed.Name}");

                if (weightedMatch > model.SimilarityMatch)
                {
                    model.SimilarityMatch = weightedMatch;
                    model.SimilarToArtistName = seed.Name;
                }
            }
        }

        return [.. candidates.Values];
    }

    async Task<List<BandModel>> IRecommendationCandidateService.GetLocalSceneAsync(TasteProfile profile, CancellationToken cancellationToken)
    {
        if (profile.Location.IsEmpty)
        {
            return [];
        }

        var genres = profile.TopGenres(5);
        var musicBrainzTask = _musicBrainzClient.GetActiveArtistsByLocationAsync(profile.Location, genres, 25);

        var bandcampTasks = genres.Take(3)
            .Select(genre => _bandcampClient.DiscoverArtistsAsync(genre, profile.Location.CountryCode, "new", 10))
            .Append(_bandcampClient.DiscoverArtistsAsync(null, profile.Location.CountryCode, "top", 10))
            .ToList();

        var results = new List<BandModel>();

        try
        {
            results.AddRange(await musicBrainzTask);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MusicBrainz local scene lookup failed");
        }

        // Without a known country Bandcamp would return worldwide results, which aren't local.
        if (profile.Location.CountryCode is not null)
        {
            foreach (var artists in await Task.WhenAll(bandcampTasks))
            {
                results.AddRange(artists.Select(artist => FromBandcamp(artist, isNewRelease: true)));
            }
        }

        foreach (var band in results)
        {
            band.AddSource(RecommendationSourceNames.LocalScene);
        }

        return results;
    }

    async Task<List<BandModel>> IRecommendationCandidateService.GetUndergroundAsync(TasteProfile profile, CancellationToken cancellationToken)
    {
        var genres = profile.TopGenres(4);
        if (genres.Count == 0)
        {
            return [];
        }

        // Tag charts are sorted by popularity; later pages hold lesser-known artists. Adventurous users go deeper.
        var page = 2 + (int)Math.Round(profile.Adventurousness * 3);

        // Last.fm is off by default (API is Pro-only since 1 Dec 2026, see LastFmOptions.Enabled).
        // Bandcamp's new releases below still feed this source.
        var tagGenres = _lastFmClient.IsEnabled ? genres : [];

        var tagTasks = tagGenres.Select(async genre =>
        {
            try
            {
                var names = await _lastFmClient.GetTopArtistsByTagAsync(genre, page, 25);
                return names.Select(name => (Name: name, Genre: genre));
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Last.fm tag lookup failed");
                return [];
            }
        });

        var bandcampTasks = genres.Take(2).Select(genre => _bandcampClient.DiscoverArtistsAsync(genre, null, "new", 8));

        var results = new List<BandModel>();

        foreach (var (name, genre) in (await Task.WhenAll(tagTasks)).SelectMany(x => x))
        {
            var model = new BandModel { Name = name, Genres = [genre] };
            model.AddReason($"Rising in {genre}");
            results.Add(model);
        }

        foreach (var artists in await Task.WhenAll(bandcampTasks))
        {
            results.AddRange(artists.Select(artist => FromBandcamp(artist, isNewRelease: true)));
        }

        foreach (var band in results)
        {
            band.AddSource(RecommendationSourceNames.Underground);
        }

        return results;
    }

    async Task IRecommendationCandidateService.LoadCoverImagesAsync(IReadOnlyList<BandModel> bands, CancellationToken cancellationToken)
    {
        var ids = bands
            .Where(band => band.IsRegistered && Guid.TryParse(band.Id, out _))
            .Select(band => Guid.Parse(band.Id!))
            .ToList();

        if (ids.Count == 0)
        {
            return;
        }

        var covers = await _dbContext.Bands
            .AsNoTracking()
            .Where(band => ids.Contains(band.Id) && band.CoverImage != null)
            .Select(band => new { band.Id, band.CoverImage })
            .ToDictionaryAsync(band => band.Id.ToString(), band => band.CoverImage!, cancellationToken);

        foreach (var band in bands)
        {
            if (band.Id is not null && covers.TryGetValue(band.Id, out var cover))
            {
                band.CoverImage = cover;
            }
        }
    }

    private static BandModel FromBandcamp(BandcampArtistModel artist, bool isNewRelease)
    {
        return new BandModel
        {
            Name = artist.Name,
            Location = ParsedLocation.Parse(artist.Location).ToString(),
            Genres = artist.Genres,
            ImageUrl = artist.ImageUrl ?? string.Empty,
            ExternalUrl = artist.BandcampUrl,
            ExternalUrls = string.IsNullOrEmpty(artist.BandcampUrl) ? [] : new Dictionary<string, string> { ["bandcamp"] = artist.BandcampUrl },
            IsNewRelease = isNewRelease
        };
    }
}
