using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;

namespace FileSearch.Worker;

public class ReconciliationWorker(ILogger<ReconciliationWorker> logger,
	IServiceScopeFactory scopeFactory) : BackgroundService
{
	private const int MaxBackoffMinutes = 60;
	
	protected override async Task ExecuteAsync(CancellationToken ct)
	{
		int attempts = 0;
		
		while (!ct.IsCancellationRequested)
		{
			TimeSpan delayTime = TimeSpan.FromMinutes(120);

			try
			{
				logger.LogInformation("ReconciliationWorker running at: {time}. (Attempt: {Attempt})", 
					DateTimeOffset.Now, attempts + 1);
			
				using var scope = scopeFactory.CreateScope();
				var optionsRepo = scope.ServiceProvider.GetRequiredService<IIndexingOptionsRepository>();
				var reconService = scope.ServiceProvider.GetRequiredService<IReconciliationWorkerService>();
				
				var options = await optionsRepo.GetLatestAsync();

				if (options is not null)
				{
					await reconService.ReconcileAsync(ct);

					attempts = 0;

					delayTime = TimeSpan.FromMinutes(Math.Max(120, 3 * options.IndexInterval));
				}
				else
				{
					logger.LogInformation("No options found, waiting {Delay} minutes.", delayTime.TotalMinutes);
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
				
				delayTime = TimeSpan.FromMinutes(Math.Min(attempts * 5, MaxBackoffMinutes));
				logger.LogError(ex, "Error in ReconciliationWorker. Retrying in {Delay}m", 
					delayTime.TotalMinutes);
			}

			try { await Task.Delay(delayTime, ct); } catch { break; }

		}
	}
}