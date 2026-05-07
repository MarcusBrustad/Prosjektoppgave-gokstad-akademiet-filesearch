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
            
            if (pathsToDelete.Count == 0)
            {
                logger.LogInformation("No indexed paths matched {Path}, nothing to delete", path);
                return Result.Success();
            }
            
            var failedCount = 0;
            foreach (var indexedPath in pathsToDelete)
            {
                var result = await DeleteIndexedPathAsync(indexedPath);
                if (!result.IsSuccess)
                {
                    failedCount++;
                    logger.LogWarning("Failed to delete path {Path}: {Error}", 
                        indexedPath.FilePath, result.Error);
                }
            }
            
            if (failedCount > 0)
            {
                logger.LogWarning(
                    "Partial failure deleting {Path}: {Failed}/{Total} paths failed", 
                    path, failedCount, pathsToDelete.Count);
            }

            
            return failedCount > 0 && pathsToDelete.Count == 1
                ? AppErrors.FileDeletionFailed
                : Result.Success();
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
            logger.LogError("Inconsistent state: path {PathId} exists but content {ContentId} has no linked paths",
                path.Id, content.Id);
            return AppErrors.FileDeletionFailed;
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
                    
                    logger.LogInformation("Deleted entire document {ContentId} (last path: {Path})", 
                        content.Id, path.FilePath);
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
                            "data may be inconsistent. Exceptions: {Exceptions}", path.FilePath, exceptions);
            return AppErrors.FileDeletionFailed;
        }

        await esRepo.DeletePathAsync(content.Id.ToString(), path.FilePath);
        await indexedPathRepo.DeleteAsync(path);
        
        logger.LogInformation("Removed path {Path} from document {ContentId} ({Remaining} paths remaining)",
            path.FilePath, content.Id, linkedPaths - 1);
        return Result.Success();
    }
    
}
