using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TuneSpace.Core.Interfaces.IServices;

namespace TuneSpace.Application.BackgroundServices;

/// <summary>
/// Periodically re-estimates each active user's scoring weights from their recent feedback and prunes old impressions.
/// </summary>
public class AdaptiveLearningBackgroundService(
    IServiceProvider serviceProvider,
    ILogger<AdaptiveLearningBackgroundService> logger) : BackgroundService
{
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly ILogger<AdaptiveLearningBackgroundService> _logger = logger;
    private static readonly TimeSpan AdaptationInterval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(AdaptationInterval, stoppingToken);
                await RunPeriodicAdaptationAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in adaptive learning background service");
            }
        }
    }

    private async Task RunPeriodicAdaptationAsync(CancellationToken stoppingToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var adaptiveLearningService = scope.ServiceProvider.GetRequiredService<IAdaptiveLearningService>();
        var userService = scope.ServiceProvider.GetRequiredService<IUserService>();

        var activeUsers = await userService.GetActiveUserIdsAsync(30);

        // One scope means one DbContext, which doesn't support parallel operations, so users run one at a time.
        foreach (var userId in activeUsers)
        {
            stoppingToken.ThrowIfCancellationRequested();

            if (!Guid.TryParse(userId, out var userGuid))
            {
                continue;
            }

            try
            {
                await adaptiveLearningService.TriggerPeriodicAdaptationAsync(userGuid);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogWarning(ex, "Periodic adaptation failed for a user");
            }
        }

        _logger.LogInformation("Completed periodic adaptation for {UserCount} active users", activeUsers.Count);
    }
}
