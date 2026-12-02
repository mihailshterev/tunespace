using Microsoft.Extensions.Logging;
using TuneSpace.Core.Common;
using TuneSpace.Core.Interfaces.IClients;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Core.Models;

namespace TuneSpace.Application.Services.MusicDiscovery;

internal class DataEnrichmentService(ILastFmClient lastFmClient, ILogger<DataEnrichmentService> logger) : IDataEnrichmentService
{
    private readonly ILastFmClient _lastFmClient = lastFmClient;
    private readonly ILogger<DataEnrichmentService> _logger = logger;

    private const int MaxConcurrentLookups = 5;

    bool IDataEnrichmentService.IsAvailable => _lastFmClient.IsEnabled;

    async Task IDataEnrichmentService.EnrichAsync(IReadOnlyList<BandModel> bands, CancellationToken cancellationToken)
    {
        // Last.fm is off by default (API is Pro-only since 1 Dec 2026, see LastFmOptions.Enabled).
        // Without it candidates keep no listener counts, so the underground listener limit has nothing to filter.
        if (!_lastFmClient.IsEnabled)
        {
            return;
        }

        using var throttle = new SemaphoreSlim(MaxConcurrentLookups);

        var tasks = bands.Where(band => !band.IsRegistered).Select(async band =>
        {
            await throttle.WaitAsync(cancellationToken);
            try
            {
                Apply(band, await _lastFmClient.GetBandDataAsync(band.Name));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogDebug(ex, "Last.fm enrichment failed for a candidate");
            }
            finally
            {
                throttle.Release();
            }
        });

        await Task.WhenAll(tasks);
    }

    async Task<BandModel?> IDataEnrichmentService.VerifyArtistAsync(string artistName)
    {
        // Last.fm is off by default (API is Pro-only since 1 Dec 2026, see LastFmOptions.Enabled).
        if (!_lastFmClient.IsEnabled)
        {
            return null;
        }

        try
        {
            var data = await _lastFmClient.GetBandDataAsync(artistName);
            return data.Listeners > 0 ? data : null;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Last.fm verification failed");
            return null;
        }
    }

    private static void Apply(BandModel band, BandModel lastFm)
    {
        band.Listeners = lastFm.Listeners;
        band.PlayCount = lastFm.PlayCount;
        band.Genres = MusicTextNormalizer.NormalizeGenres(band.Genres.Concat(lastFm.Genres));

        if (!string.IsNullOrEmpty(lastFm.ExternalUrl))
        {
            band.ExternalUrls.TryAdd("lastfm", lastFm.ExternalUrl);
            if (string.IsNullOrEmpty(band.ExternalUrl))
            {
                band.ExternalUrl = lastFm.ExternalUrl;
            }
        }
    }
}
