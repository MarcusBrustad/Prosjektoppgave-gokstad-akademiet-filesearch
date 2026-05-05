using System.Text;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class ReconciliationWorkerService(IHashedContentRepository hashedContentRepo,
	IElasticsearchFileRepository esRepo,
	ILogger<ReconciliationWorkerService> logger,
	IConfiguration configuration) : IReconciliationWorkerService
{
	public async Task ReconcileAsync(CancellationToken ct = default)
	{
		var dbResult = (await hashedContentRepo.GetAllAsync()).ToList();
		var esResult = await esRepo.GetAllAsync();

		var dbIds = dbResult.Select(d => d.Id.ToString()).ToHashSet();
		var esIds = esResult.Select(d => d.Id.ToString()).ToHashSet();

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

		if (deleteFromDb.Count > 0 || deleteFromEs.Count > 0)
			await WriteAuditLogAsync(deleteFromDb.Select(d => d.Id.ToString()), deleteFromEs);
	}

	private async Task WriteAuditLogAsync(IEnumerable<string> dbOrphans, IEnumerable<string> esOrphans)
	{
		var auditLogPath = configuration["ReconciliationAudit:LogPath"]
			?? Path.Combine("logs", "reconciliation-audit.log");
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(auditLogPath))!);

		var timestamp = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss");
		var sb = new StringBuilder();
		foreach (var id in dbOrphans)
			sb.AppendLine($"{timestamp} | DB_ORPHAN_DELETED  | {id}");
		foreach (var id in esOrphans)
			sb.AppendLine($"{timestamp} | ES_ORPHAN_DELETED  | {id}");

		await File.AppendAllTextAsync(auditLogPath, sb.ToString());
	}
}