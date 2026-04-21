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
    IS3Repository s3Repo,
    IElasticsearchFileRepository esRepo,
    ILogger<DeleteFileService> logger) : IDeleteFileService
{
    public async Task<Result> DeleteFilePathAsync(string s3Key, string path)
    {
        try
        {
            var maybeId = ParseFileId(s3Key);
            if (maybeId is not { } contentId)
                return AppErrors.InvalidKey;

            var result = await GetContentAndLinkedPathsAsync(contentId);
            if (result is not { } pair)
                return AppErrors.FileNotFound;

            (HashedContent content, List<IndexedPath> paths) = pair;

            if (paths.Count == 1)
                return await DeleteFullFileAsync(content, paths);
            
            var currPath = paths.FirstOrDefault(t => t.FilePath == path);
            if (currPath is null) 
                return AppErrors.FileNotFound;
            
            return await DeletePathIndexAndDb(currPath, contentId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occured");
            return AppErrors.FileDeletionFailed;
        }
    }

    public async Task<Result> DeleteFileAsync(string s3Key)
    {
        try
        {
            var maybeId = ParseFileId(s3Key);
            if (maybeId is not { } contentId)
                return AppErrors.InvalidKey;

            var result = await GetContentAndLinkedPathsAsync(contentId);
            if (result is not { } pair)
                return AppErrors.FileNotFound;

            (HashedContent content, List<IndexedPath> paths) = pair;
            
            return await DeleteFullFileAsync(content, paths);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occured.");
            return AppErrors.FileDeletionFailed;
        }
        
    }

    private async Task<(HashedContent, List<IndexedPath>)?> GetContentAndLinkedPathsAsync(Guid contentId)
    {
        var content = await hashedContentRepo.GetByIdAsync(contentId);
        if (content is null)
            return null;

        var paths = (await indexedPathRepo.GetPathsLinkedToContentAsync(contentId)).ToList();
        
        if (paths.Count == 0)
            return null;
        return (content, paths);
    }

    private static Guid? ParseFileId(string s3Key) => Guid.TryParse(s3Key, out Guid result) ? result : null;

    private async Task<Result> DeleteFullFileAsync(HashedContent content, List<IndexedPath> paths)
    {
        try
        {
            await esRepo.DeleteFileAsync(content.Id.ToString());
            await s3Repo.DeleteAsync(content.Id.ToString());
            await indexedPathRepo.DeleteMultipleAsync(paths);
            await hashedContentRepo.DeleteAsync(content);

            return Result.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Failed to delete file {contentId} with {amount} linked paths",
                content.Id,
                paths.Count);

            return AppErrors.FileDeletionFailed;
        }
    }

    private async Task<Result> DeletePathIndexAndDb(IndexedPath indexedPath, Guid contentId)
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
}   