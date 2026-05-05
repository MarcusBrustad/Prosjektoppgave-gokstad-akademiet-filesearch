using FileSearch.Core.Configuration;
using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class IndexingWorkerService(
    IFileProcessingService processingService,
    ILogger<IndexingWorkerService> logger) : IIndexingWorkerService
{
    public async Task<Result> RunIndexingAsync(IndexingOptions options, CancellationToken ct)
    {
        var root = options.RootDirectory;
        var recursive = options.IncludeSubDirectories;
        var targetExtensions = options.TargetExtensions;

        var stack = new Stack<string>();
        stack.Push(root);

        int indexed = 0, unchanged = 0, failed = 0, skipped = 0;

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
                            indexed++;
                    }
                    else
                    {
                        failed++;
                        logger.LogError("Failed: {File} - {Error}", Path.GetFileName(file), result.Error?.Description);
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

        return Result.Success();
    }
}