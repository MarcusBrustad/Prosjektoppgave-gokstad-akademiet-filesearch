using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;

namespace FileSearch.Worker;

public class DeletionWorker(ILogger<DeletionWorker> logger,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    //TODO: Fix ext
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while(!ct.IsCancellationRequested)
        {
            logger.LogInformation("DeletionWorker running at: {time}", DateTimeOffset.Now);
            using var scope = scopeFactory.CreateScope();
            var optionsRepo = scope.ServiceProvider.GetRequiredService<IIndexingOptionsRepository>();
            var deletionService = scope.ServiceProvider.GetRequiredService<IDeletionService>();
            var options = await optionsRepo.GetLatestAsync();

            if (options is null)
            {
                logger.LogInformation("No indexing options found, waiting...");
                await Task.Delay(TimeSpan.FromMinutes(1), ct);
                continue;
            }

            var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            var watcherTask = deletionService.StartWatchingAsync(options, cts.Token);
            var timerTask = Task.Delay(TimeSpan.FromMinutes(1), ct);
            await Task.WhenAny(watcherTask, 
                timerTask);
            
            cts.Cancel();
            try
            {
                await watcherTask;
            }
            catch (OperationCanceledException)
            {
                
            }
            cts.Dispose();
        }   
    }
    
}
