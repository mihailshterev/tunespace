using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TuneSpace.Core.Interfaces.IServices;
using TuneSpace.Infrastructure.Data;

namespace TuneSpace.Application.BackgroundServices;

/// <summary>
/// Keeps the vector index complete: adds registered bands that aren't indexed, refreshes all of them daily (profiles
/// change), and embeds artists stored without an embedding (new rows, or all rows after the model changed).
/// If Ollama or the embedding model is unavailable it simply tries again on the next run.
/// </summary>
public class EmbeddingIndexBackgroundService(
    IServiceProvider serviceProvider,
    ILogger<EmbeddingIndexBackgroundService> logger) : BackgroundService
{
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly ILogger<EmbeddingIndexBackgroundService> _logger = logger;

    private static readonly TimeSpan RunInterval = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan FullRefreshInterval = TimeSpan.FromDays(1);
    private const int BatchSize = 32;
    private const int MaxBatchesPerRun = 50;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var lastFullRefresh = DateTime.MinValue;

        // Let the app finish starting (and the model finish downloading) before the first run.
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var fullRefresh = DateTime.UtcNow - lastFullRefresh >= FullRefreshInterval;
                await IndexRegisteredBandsAsync(fullRefresh, stoppingToken);
                if (fullRefresh)
                {
                    lastFullRefresh = DateTime.UtcNow;
                }

                await EmbedMissingAsync(stoppingToken);
                await Task.Delay(RunInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Embedding indexing run failed; retrying later");
                await Task.Delay(RunInterval, stoppingToken);
            }
        }
    }

    private async Task IndexRegisteredBandsAsync(bool includeIndexed, CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<TuneSpaceDbContext>();
        var vectorSearchService = scope.ServiceProvider.GetRequiredService<IVectorSearchService>();

        var indexedBandIds = dbContext.ArtistEmbeddings.Where(a => a.BandId != null).Select(a => a.BandId!.Value);
        var bands = await dbContext.Bands
            .AsNoTracking()
            .Where(band => includeIndexed || !indexedBandIds.Contains(band.Id))
            .ToListAsync(stoppingToken);

        foreach (var band in bands)
        {
            stoppingToken.ThrowIfCancellationRequested();
            await vectorSearchService.IndexRegisteredBandAsync(band, stoppingToken);
        }

        if (bands.Count > 0)
        {
            _logger.LogInformation("Indexed {Count} registered bands", bands.Count);
        }
    }

    private async Task EmbedMissingAsync(CancellationToken stoppingToken)
    {
        var total = 0;

        for (var batch = 0; batch < MaxBatchesPerRun; batch++)
        {
            using var scope = _serviceProvider.CreateScope();
            var vectorSearchService = scope.ServiceProvider.GetRequiredService<IVectorSearchService>();

            var embedded = await vectorSearchService.EmbedMissingAsync(BatchSize, stoppingToken);
            total += embedded;

            // Nothing left, or the model is unavailable.
            if (embedded < BatchSize)
            {
                break;
            }
        }

        if (total > 0)
        {
            _logger.LogInformation("Embedded {Count} artists", total);
        }
    }
}
