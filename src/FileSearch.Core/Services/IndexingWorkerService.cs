using System.Text;
using FileSearch.Core.Configuration;
using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class IndexingWorkerService(
    IFileProcessingService processingService,
    ILogger<IndexingWorkerService> logger,
    IConfiguration configuration) : IIndexingWorkerService
{
    public async Task<Result> RunIndexingAsync(IndexingOptions options, CancellationToken ct)
    {
        var root = options.RootDirectory;
        var recursive = options.IncludeSubDirectories;
        var targetExtensions = options.TargetExtensions;

        var stack = new Stack<string>();
        stack.Push(root);

        int indexed = 0, unchanged = 0, failed = 0, skipped = 0;
        var auditEntries = new StringBuilder();
        var timestamp = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss");

        while (stack.Count > 0 && !ct.IsCancellationRequested)
        {
            var currentDir = stack.Pop();
            try
            {
                foreach (var file in Directory.EnumerateFiles(currentDir))
                {
                    var ext = Path.GetExtension(file);
                    if (!targetExtensions.Contains(ext))
                    {
                        await processingService.FileNotIndexedAsync(file, NotIndexedPathType.File,
                            FailureReason.UnsupportedExtension);
                        skipped++;
                        continue;
                    }

                    var result = await processingService.ProcessIncomingFileAsync(FileData.Create(file, File.GetLastWriteTimeUtc(file)));

                    if (result.IsSuccess)
                    {
                        if (result.Value?.Id == Guid.Empty)
                            unchanged++;
                        else
                        {
                            indexed++;
                            auditEntries.AppendLine($"{timestamp} | INDEXED | {file}");
                        }
                    }
                    else
                    {
                        failed++;
                        logger.LogError("Failed: {File} - {Error}", Path.GetFileName(file), result.Error?.Description);
                        auditEntries.AppendLine($"{timestamp} | FAILED  | {file} | {result.Error?.Description}");
                    }
                }

                if (!recursive)
                    continue;
                foreach (var subDir in Directory.EnumerateDirectories(currentDir))
                    stack.Push(subDir);
            }
            catch (UnauthorizedAccessException ex)
            {
                logger.LogError(ex, "No Access to Directory");
                await processingService.FileNotIndexedAsync(currentDir, NotIndexedPathType.Directory,
                    FailureReason.UnauthorizedAccess);
            }

            await Task.Yield();
        }

        logger.LogInformation(
            "Indexing complete — Indexed: {Indexed} | Unchanged: {Unchanged} | Failed: {Failed} | Skipped: {Skipped}",
            indexed, unchanged, failed, skipped);

        if (auditEntries.Length > 0)
        {
            var auditLogPath = configuration["IndexingAudit:LogPath"]
                ?? Path.Combine("logs", "indexing-audit.log");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(auditLogPath))!);
            await File.AppendAllTextAsync(auditLogPath, auditEntries.ToString(), ct);
        }

        return Result.Success();
    }
}