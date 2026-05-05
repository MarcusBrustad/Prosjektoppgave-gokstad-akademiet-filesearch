using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class ReconciliationWorkerService(IHashedContentRepository hashedContentRepo,
	IElasticsearchFileRepository esRepo,
	ILogger<ReconciliationWorkerService> logger) : IReconciliationWorkerService
{
	public async Task ReconcileAsync(CancellationToken ct = default)
	{
		var dbResult = (await hashedContentRepo.GetAllAsync()).ToList();
		var esResult = await esRepo.GetAllAsync();
		
		var dbIds = dbResult.Select(d => d.Id.ToString()).ToHashSet();
		var esIds = esResult.Select(d => d.Id.ToString()).ToHashSet();
		
		// -- Check and delete from db --
		var deleteFromDb = dbResult.Where(d => !esIds.Contains(d.Id.ToString())).ToList();
		if (deleteFromDb.Count > 0)
			await hashedContentRepo.DeleteManyAsync(deleteFromDb);
		
		
		var deleteFromEs = esIds.Except(dbIds).ToList();
		if (deleteFromEs.Count > 0)
			await esRepo.DeleteManyAsync(deleteFromEs);
		
		logger.LogInformation(
			"Reconciliation complete — removed {DbCount} DB orphans, {EsCount} ES orphans",
			deleteFromDb.Count,
			deleteFromEs.Count);
	}
	
}