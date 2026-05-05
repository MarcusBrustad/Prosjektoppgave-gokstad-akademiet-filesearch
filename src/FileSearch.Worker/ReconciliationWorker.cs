using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;

namespace FileSearch.Worker;

public class ReconciliationWorker(ILogger<ReconciliationWorker> logger,
	IServiceScopeFactory scopeFactory) : BackgroundService
{
	protected override async Task ExecuteAsync(CancellationToken ct)
	{
		while (!ct.IsCancellationRequested)
		{
			logger.LogInformation("ReconciliationWorker running at: {time}", DateTimeOffset.Now);
			
			using var scope = scopeFactory.CreateScope();
			var optionsRepo = scope.ServiceProvider.GetRequiredService<IIndexingOptionsRepository>();
			var reconService = scope.ServiceProvider.GetRequiredService<IReconciliationWorkerService>();
			var options = await optionsRepo.GetLatestAsync();

			if (options is null)
			{
				logger.LogInformation("No options found, waiting...");
				await Task.Delay(TimeSpan.FromMinutes(120), ct);
				continue;
			}

			var reconciliationInterval = TimeSpan.FromMinutes(
				Math.Max(120, 3 * options.IndexInterval));
			await reconService.ReconcileAsync(ct);
			await Task.Delay(reconciliationInterval, ct);

		}
	}
}