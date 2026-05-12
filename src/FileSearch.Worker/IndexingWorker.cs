using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;

namespace FileSearch.Worker;

public class IndexingWorker(
    ILogger<IndexingWorker> logger,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    private const int MaxBackoffMinutes = 15;
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        int attempts = 0;
        
        while (!ct.IsCancellationRequested)
        {
            TimeSpan delayTime = TimeSpan.FromMinutes(1);

            try
            {
                logger.LogInformation("IndexingWorker running at: {time}. (Attempt: {Attempt}).", 
                    DateTimeOffset.Now, attempts + 1);

                using var scope = scopeFactory.CreateScope();
                var optionsRepo = scope.ServiceProvider.GetRequiredService<IIndexingOptionsRepository>();
                var indexingService = scope.ServiceProvider.GetRequiredService<IIndexingWorkerService>();

                var options = await optionsRepo.GetLatestAsync();

                if (options is not null)
                {
                    await indexingService.RunIndexingAsync(options, ct);
                    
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
                int backoffMinutes = Math.Min(attempts, MaxBackoffMinutes);
                delayTime = TimeSpan.FromMinutes(backoffMinutes);
                
                logger.LogError(ex, "Fatal error in IndexingWorker loop. Attempt {Attempts} failed. Retrying in {Delay} minutes.", 
                    attempts, delayTime.TotalMinutes);
            }

            try { await Task.Delay(delayTime, ct); } catch { break; }
            
        }
    }
}