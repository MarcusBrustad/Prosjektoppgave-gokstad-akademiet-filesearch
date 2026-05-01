using FileSearch.Core.Configuration;
using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class IndexingService(
    IFileProcessingService processingService,
    ILogger<IndexingService> logger) : IIndexingService
{
    public async Task<Result> RunIndexingAsync(IndexingOptions options, CancellationToken ct)
    {
        var root = options.RootDirectory;
        var recursive = options.IncludeSubDirectories;
        var targetExtensions = options.TargetExtensions;

        var stack = new Stack<string>();
        stack.Push(root);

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
                        continue;
                    }

                    await processingService.ProcessIncomingFileAsync(FileData.Create(file, File.GetLastWriteTimeUtc(file)));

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

        return Result.Success();
    }
}