using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;

namespace FileSearch.Worker;

public class IndexingWorker(
    ILogger<IndexingWorker> logger,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            logger.LogInformation("IndexingWorker running at: {time}", DateTimeOffset.Now);
            using var scope = scopeFactory.CreateScope();
            var optionsRepo = scope.ServiceProvider.GetRequiredService<IIndexingOptionsRepository>();
            var indexingService = scope.ServiceProvider.GetRequiredService<IIndexingWorkerService>();
            var options = await optionsRepo.GetLatestAsync();
            

            if (options is null)
            {
                logger.LogInformation("No indexing options found, waiting...");
                await Task.Delay(TimeSpan.FromMinutes(1), ct);
                continue;
            }
            
            await indexingService.RunIndexingAsync(options, ct);
            await Task.Delay(TimeSpan.FromMinutes(options.IndexInterval), ct);
        }
    }
}