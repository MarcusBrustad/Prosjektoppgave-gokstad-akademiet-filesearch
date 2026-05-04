using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class DeleteFileService(
    IHashedContentRepository hashedContentRepo,
    IIndexedPathRepository indexedPathRepo,
    IElasticsearchFileRepository esRepo,
    ILogger<DeleteFileService> logger) : IDeleteFileService
{
    public async Task<Result> DeleteFileAsync(string path)
    {
        try
        {
            var pathsToDelete = (await indexedPathRepo.GetByBasePathAsync(path)).ToList();

            var anyFailed = false;
            foreach (var indexedPath in pathsToDelete)
            {
                var result = await DeleteIndexedPathAsync(indexedPath);
                if (!result.IsSuccess)
                {
                    anyFailed = true;
                    logger.LogWarning("Failed to delete path {Path}: {Error}", indexedPath.FilePath, result.Error);
                }
            }

            // Single-file deletion: propagate failure so the caller knows it didn't work.
            // Directory deletion: best-effort — partial failures are already logged as warnings.
            return anyFailed && pathsToDelete.Count == 1 ? AppErrors.FileDeletionFailed : Result.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occurred.");
            return AppErrors.FileDeletionFailed;
        }
    }

    private async Task<Result> DeleteIndexedPathAsync(IndexedPath path)
    {
        var content = await hashedContentRepo.GetByIdAsync(path.HashedContentId);
        if (content is null)
            return AppErrors.FileNotFound;

        var linkedPaths = (await indexedPathRepo.GetPathsLinkedToContentAsync(content.Id)).ToList().Count;
        if (linkedPaths == 0)
        {
            logger.LogWarning("Content {Id} has no linked paths, cleaning up orphan", content.Id);
            await hashedContentRepo.DeleteAsync(content);
            return Result.Success();
        }

        if (linkedPaths == 1)
        {
            await esRepo.DeleteFileAsync(content.Id.ToString());
            var attempts = 0;
            var exceptions = new HashSet<Exception>();
            while (attempts < 3)
            {
                try
                {
                    await indexedPathRepo.DeleteAsync(path);
                    await hashedContentRepo.DeleteAsync(content);
                    return Result.Success();
                }
                catch (Exception ex)
                {
                    attempts++;
                    exceptions.Add(ex);
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempts)));
                }
            }

            logger.LogError("DB delete failed after es delete for {Path}, " +
                            "data may be inconsistent. Exeptions: {Exceptions}", path.FilePath, exceptions);
            return AppErrors.FileDeletionFailed;
        }

        await esRepo.DeletePathAsync(content.Id.ToString(), path.FilePath);
        await indexedPathRepo.DeleteAsync(path);
        return Result.Success();
    }
    
}
