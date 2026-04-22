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
            var pathsToDelete = await indexedPathRepo.GetByBasePathAsync(path);
            
            foreach (var indexedPath in pathsToDelete)
            {
                var result = await DeleteIndexedPathAsync(indexedPath);
                if (!result.IsSuccess)
                    logger.LogWarning("Failed to delete path {Path}: {Error}", indexedPath.FilePath, result.Error);
            }
            return Result.Success();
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
            return AppErrors.FileNotFound;

        if (linkedPaths == 1)
        {
            await esRepo.DeleteFileAsync(content.Id.ToString());
            await indexedPathRepo.DeleteAsync(path);
            await hashedContentRepo.DeleteAsync(content);
            return Result.Success();
        }

        await esRepo.DeletePathAsync(content.Id.ToString(), path.FilePath);
        await indexedPathRepo.DeleteAsync(path);
        return Result.Success();
    }
    
}
