using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Linq;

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
            var pathsToDelete = await GetAllPathsToDeleteAsync(path);
            if (pathsToDelete.Count == 0)
                return Result.Success();
            foreach (var indexedPath in pathsToDelete)
            {
                await DoDeletionAsync(indexedPath);
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occured.");
            return AppErrors.FileDeletionFailed;
        }
        return Result.Success();
        
    }

    private async Task<Result> DoDeletionAsync(IndexedPath path)
    {
        try
        {
            var result = await GetContentAndLinkedPathsAsync(path);
            if (result is not { } pair)
                return AppErrors.FileDeletionFailed;
            (HashedContent content, List<IndexedPath> paths) = pair;

            if (paths.Count == 1)
                return await DeleteFullFileAsync(content, paths.First());

            var pathToDelete = paths.FirstOrDefault(p => p.FilePath == path.FilePath);
            if (pathToDelete is not null)
                return AppErrors.FileNotFound;
            return await DeletePathIndexAndDbAsync(path, content.Id);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occured.");
            return AppErrors.FileDeletionFailed;
        }
        
    }

    private async Task<(HashedContent, List<IndexedPath>)?> GetContentAndLinkedPathsAsync(IndexedPath path)
    {
        var indexedPath = await indexedPathRepo.GetByIdAsync(path.Id);
        if (indexedPath == null)
            return null;
        var content = await hashedContentRepo.GetByIdAsync(indexedPath.HashedContentId);
        if (content is null)
            return null;

        var paths = (await indexedPathRepo.GetPathsLinkedToContentAsync(content.Id)).ToList();
        
        if (paths.Count == 0)
            return null;
        return (content, paths);
    }
    
    private async Task<Result> DeleteFullFileAsync(HashedContent content, IndexedPath path)
    {
        try
        {
            await esRepo.DeleteFileAsync(content.Id.ToString());
            await indexedPathRepo.DeleteAsync(path);
            await hashedContentRepo.DeleteAsync(content);

            return Result.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Failed to delete file {contentId} wit",
                content.Id);

            return AppErrors.FileDeletionFailed;
        }
    }

    private async Task<Result> DeletePathIndexAndDbAsync(IndexedPath indexedPath, Guid contentId)
    {
        try
        {
            await esRepo.DeletePathAsync(contentId.ToString(), indexedPath.FilePath);
            await indexedPathRepo.DeleteAsync(indexedPath);

            return Result.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to delete {path}", indexedPath.FilePath);
            return AppErrors.FileDeletionFailed;
        }
    }

    private async Task<List<IndexedPath>> GetAllPathsToDeleteAsync(string path)
    {
        try
        {
            if (Directory.Exists(path))
                return await indexedPathRepo.GetByBasePathAsync(path);
            var indexedPath = await indexedPathRepo.GetByPathAsync(path);
            return indexedPath is not null ? [indexedPath] : [];
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Could not find IndexedPath {path}", path);
            return [];
        }
    }
}   