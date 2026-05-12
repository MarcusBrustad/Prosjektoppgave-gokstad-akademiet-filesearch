using System.Text;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public partial class ReconciliationWorkerService(
	IHashedContentRepository hashedContentRepo,
	IIndexedPathRepository indexedPathRepo,
	IDeleteFileService deleteFileService,
	IElasticsearchFileRepository esRepo,
	ILogger<ReconciliationWorkerService> logger,
	IConfiguration configuration) : IReconciliationWorkerService
{
	public async Task ReconcileAsync(CancellationToken ct = default)
	{
		try
		{
			logger.LogInformation("Starting disk validation...");
			var allPaths = await indexedPathRepo.GetAllAsync();
			var diskCleanupCount = 0;

			foreach (var pathEntry in allPaths)
			{
				if (ct.IsCancellationRequested) break;

				if (!File.Exists(pathEntry.FilePath))
				{
					LogFileNotFoundOnDiskRemovingPath(logger, pathEntry.FilePath);
					await deleteFileService.DeleteFileAsync(pathEntry.FilePath);
					diskCleanupCount++;
				}
			}
			
			if (diskCleanupCount > 0)
				LogDiskValidationCompleteCleanedUpCountMissingFiles(logger, diskCleanupCount);
			
			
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

			LogReconciliationCompleteRemovedDbcountDbOrphansEscountEsOrphans(logger, deleteFromDb.Count, deleteFromEs.Count);

			if (deleteFromDb.Count > 0 || deleteFromEs.Count > 0)
			{
				try
				{
					await WriteAuditLogAsync(deleteFromDb.Select(d => d.Id.ToString()), deleteFromEs, ct);
				}
				catch (Exception ex)
				{
					logger.LogWarning(ex, "Reconciliation finished, but could not write audit log.");
				}
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			logger.LogError(ex, "A fatal error occurred during reconciliation process.");
			throw;
		}
	}

	private async Task WriteAuditLogAsync(IEnumerable<string> dbOrphans, 
		IEnumerable<string> esOrphans,
		CancellationToken ct)
	{
		var auditLogPath = configuration["ReconciliationAudit:LogPath"]
			?? Path.Combine("logs", "reconciliation-audit.log");
		
		var directory = Path.GetDirectoryName(Path.GetFullPath(auditLogPath));
		if (directory != null) Directory.CreateDirectory(directory);

		var timestamp = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss");
		var sb = new StringBuilder();
		
		foreach (var id in dbOrphans)
			sb.AppendLine($"{timestamp} | DB_ORPHAN_DELETED  | {id}");
		
		foreach (var id in esOrphans)
			sb.AppendLine($"{timestamp} | ES_ORPHAN_DELETED  | {id}");

		await File.AppendAllTextAsync(auditLogPath, sb.ToString(), ct);
	}

	[LoggerMessage(LogLevel.Information, "Disk validation complete. Cleaned up {Count} missing files.")]
	static partial void LogDiskValidationCompleteCleanedUpCountMissingFiles(ILogger<ReconciliationWorkerService> logger, int Count);

	[LoggerMessage(LogLevel.Information, "File not found on disk, removing: {path}")]
	static partial void LogFileNotFoundOnDiskRemovingPath(ILogger<ReconciliationWorkerService> logger, string path);

	[LoggerMessage(LogLevel.Information, "Reconciliation complete — removed {DbCount} DB orphans, {EsCount} ES orphans")]
	static partial void LogReconciliationCompleteRemovedDbcountDbOrphansEscountEsOrphans(ILogger<ReconciliationWorkerService> logger, int DbCount, int EsCount);
}