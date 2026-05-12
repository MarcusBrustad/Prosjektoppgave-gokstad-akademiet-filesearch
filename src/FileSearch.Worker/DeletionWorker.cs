using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;

namespace FileSearch.Worker;

public class DeletionWorker(ILogger<DeletionWorker> logger,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    private const int MaxBackoffMinutes = 15;
    
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        int attempts = 0;
        
        while(!ct.IsCancellationRequested)
        {
            TimeSpan delayTime = TimeSpan.FromMinutes(1);
            
            try
            {
                logger.LogInformation("DeletionWorker running at: {time}. (Attempt: {Attempt})",
                    DateTimeOffset.Now, attempts + 1);

                using var scope = scopeFactory.CreateScope();
                var optionsRepo = scope.ServiceProvider.GetRequiredService<IIndexingOptionsRepository>();
                var deletionService = scope.ServiceProvider.GetRequiredService<IDeletionWorkerService>();

                var options = await optionsRepo.GetLatestAsync();

                if (options is not null)
                {
                    await deletionService.StartWatchingAsync(options, ct);
                    
                    attempts = 0;
                    delayTime = TimeSpan.FromMinutes(options.IndexInterval);
                }
                else
                {
                    logger.LogInformation("No indexing options found, waiting {Delay} minute...",
                        delayTime.TotalMinutes);
                    attempts = 0;
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                attempts++;
                delayTime = TimeSpan.FromMinutes(Math.Min(attempts, MaxBackoffMinutes));
                logger.LogError(ex, "Error in DeletionWorker. Retrying in {Delay}m", delayTime.TotalMinutes);
            }

            try { await Task.Delay(delayTime, ct); } catch { break; }
        }   
    }
    
}
