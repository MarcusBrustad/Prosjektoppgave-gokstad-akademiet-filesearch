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
    public async Task<Result> DeleteTitleAsync(string s3Key, string fileName)
    {
        try
        {
            var maybeId = ParseFileId(s3Key);
            if (maybeId is not { } contentId)
                return AppErrors.InvalidKey;

            var result = await GetContentAndLinkedTitlesAsync(contentId);
            if (result is not { } pair)
                return AppErrors.FileNotFound;

            (HashedContent content, List<IndexedPath> titles) = pair;

            if (titles.Count == 1)
                return await DeleteFullFileAsync(content, titles);
            
            var title = titles.FirstOrDefault(t => t.FilePath == fileName);
            if (title is null) 
                return AppErrors.FileNotFound;
            
            return await DeleteTitleIndexAndDb(title, contentId);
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

            var result = await GetContentAndLinkedTitlesAsync(contentId);
            if (result is not { } pair)
                return AppErrors.FileNotFound;

            (HashedContent content, List<IndexedPath> titles) = pair;
            
            return await DeleteFullFileAsync(content, titles);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error occured.");
            return AppErrors.FileDeletionFailed;
        }
        
    }

    private async Task<(HashedContent, List<IndexedPath>)?> GetContentAndLinkedTitlesAsync(Guid contentId)
    {
        var content = await hashedContentRepo.GetByIdAsync(contentId);
        if (content is null)
            return null;

        var titles = (await indexedPathRepo.GetTitlesLinkedToContentAsync(contentId)).ToList();
        
        if (titles.Count == 0)
            return null;
        return (content, titles);
    }

    private static Guid? ParseFileId(string s3Key) => Guid.TryParse(s3Key, out Guid result) ? result : null;

    private async Task<Result> DeleteFullFileAsync(HashedContent content, List<IndexedPath> titles)
    {
        try
        {
            await esRepo.DeleteFileAsync(content.Id.ToString());
            await s3Repo.DeleteAsync(content.Id.ToString());
            await indexedPathRepo.DeleteMultipleAsync(titles);
            await hashedContentRepo.DeleteAsync(content);

            return Result.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex,
                "Failed to delete file {contentId} with {amount} linked titles",
                content.Id,
                titles.Count);

            return AppErrors.FileDeletionFailed;
        }
    }

    private async Task<Result> DeleteTitleIndexAndDb(IndexedPath indexedPath, Guid contentId)
    {
        try
        {
            await esRepo.DeleteTitleAsync(contentId.ToString(), indexedPath.FilePath);
            await indexedPathRepo.DeleteAsync(indexedPath);

            return Result.Success();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to delete {filename}", indexedPath.FilePath);
            return AppErrors.FileDeletionFailed;
        }
    }
}   