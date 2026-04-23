using System.Security.Cryptography;
using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class FileProcessingService(
    IHashedContentRepository hashedContentRepository,
    IElasticsearchFileRepository esRepository,
    IIndexedPathRepository indexedPathRepository,
    ILogger<FileProcessingService> logger)
    : IFileProcessingService
{
    // TODO: Se på å bruke transaction
    public async Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(FileData file)
    {
        try
        {
            var entryPath = await indexedPathRepository.GetByPathAsync(file.FilePath);
            if (entryPath != null)
            {
                if (entryPath.LastWriteTime == File.GetLastWriteTime(file.FilePath))
                    return FileProcessedDto.Unchanged(file.FilePath);
                
                using var stream = File.OpenRead(file.FilePath);
                
                var contentHash = await HashContent(stream);
                var existingHash = await hashedContentRepository.GetByIdAsync(entryPath.HashedContentId);
                if (existingHash?.ContentHash == contentHash)
                {
                    var updatedPath = entryPath with { LastWriteTime = File.GetLastWriteTime(file.FilePath) };
                    await indexedPathRepository.UpdateAsync(updatedPath);
                    return FileProcessedDto.FromIndexedPath(updatedPath);
                }
                return await ProcessReindexAsync(entryPath, file, contentHash);
            }
            
            using var newStream = File.OpenRead(file.FilePath);
            var newContentHash = await HashContent(newStream);

            var existingContent = await hashedContentRepository.GetHashedContentByHash(newContentHash);
            if (existingContent is not null)
            {
                return await ProcessOnlyPath(existingContent, file);
            }

            return await ProcessFullFile(file, newContentHash);
        
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing file {File}", file.FilePath);
            return AppErrors.FileProcessingFailed;
        }
    }


    private async Task<Result<FileProcessedDto>> ProcessFullFile(FileData file, string contentHash)
    {
        using var stream = File.OpenRead(file.FilePath);
        var textContent = await GetContentString(stream);
        var hashedContent = await AddHashedContentToDb(contentHash);
        
        var indexedPath= await AddFilePathToDb(file.FilePath, File.GetLastWriteTime(file.FilePath), hashedContent.Id);
        if (indexedPath is null)
            return await RollbackFullFileAsync(hashedContent, AppErrors.FileProcessingFailed);
        
        var esFile = FileDocument.Create([file.FilePath], textContent, hashedContent.Id.ToString());        
        var indexed = await AddFileToIndex(esFile);
        if (indexed is null)
            return await RollbackFullFileAsync(hashedContent, AppErrors.IndexFailed, indexedPath);
        
        return FileProcessedDto.FromIndexedPath(indexedPath);
    }
    
    private async Task<Result<FileProcessedDto>> ProcessOnlyPath(HashedContent hashedContent, FileData file)
    {
        var linkedPaths = await indexedPathRepository.GetPathsLinkedToContentAsync(hashedContent.Id);
        if (linkedPaths.Any(t => t.FilePath == file.FilePath))
            return AppErrors.DuplicateFile;

        var addedPath = await AddFilePathToDb(file.FilePath, File.GetLastWriteTime(file.FilePath),hashedContent.Id);
        if (addedPath is null)
            return AppErrors.FileProcessingFailed;

        var pathAddedToIndex = await AddPathToIndexedFile($"{hashedContent.Id}",
            addedPath.FilePath);
        if (!pathAddedToIndex)
            return await RollbackPathAsync(addedPath, AppErrors.IndexFailed);

        return FileProcessedDto.FromIndexedPath(addedPath);
    }

    private async Task<IndexedPath?> AddFilePathToDb(string filePath, DateTime lastWriteTime, Guid hashedContentId)
    {
        try
        {
            var pathData = IndexedPath.Create(filePath, lastWriteTime, hashedContentId);
            return await indexedPathRepository.CreateAsync(pathData);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing file {FileName}", filePath);
            return null;
        }
    }

    private async Task<HashedContent> AddHashedContentToDb(string contentHash)
    {
        var hashedContentData = HashedContent.Create(contentHash);
        return await hashedContentRepository.CreateAsync(hashedContentData);
    }

    private async Task<bool> AddPathToIndexedFile(string hashedContentId, string newPath)
    {
        try
        {
            await esRepository.AddPathAsync(hashedContentId, newPath);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding file path {FilePath} to index", newPath);
            return false;
        }
    }

    private async Task<FileDocument?> AddFileToIndex(FileDocument file)
    {
        try
        {
            return await esRepository.IndexFileAsync(file);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error indexing file with content hash {ContentHash}", file.HashedContentId);
            return null;
        }
    }

    private async Task<Result<FileProcessedDto>> RollbackFullFileAsync(
        HashedContent hashedContent, Result<FileProcessedDto> failureResult,
        IndexedPath? filePath = null)
    {
        var deleted = await DeleteFullFile(hashedContent, filePath);
        if (!deleted)
            logger.LogError("Rollback failed for file {FileName}", filePath);
        return deleted ? failureResult : AppErrors.RollbackFailed;
    }

    private async Task<Result<FileProcessedDto>> RollbackPathAsync(
        IndexedPath indexedPath, Result<FileProcessedDto> failureResult)
    {
        var deleted = await DeletePathsWhereAdded(indexedPath);
        if (!deleted)
            logger.LogError("Rollback failed for indexedPath {FilePath}", indexedPath.FilePath);
        return deleted ? failureResult : AppErrors.RollbackFailed;
    }

    private async Task<bool> DeletePathsWhereAdded(IndexedPath indexedPath)
    {
        try
        {
            await indexedPathRepository.DeleteAsync(indexedPath);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting indexedPath {FilePath}", indexedPath.FilePath);
            return false;
        }
    }

    private async Task<bool> DeleteFullFile(HashedContent hashedContent, IndexedPath? filePath = null)
    {
        try
        {
            if (filePath is not null)
                await indexedPathRepository.DeleteAsync(filePath);

            await hashedContentRepository.DeleteAsync(hashedContent);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    
    private async Task<string> HashContent(Stream stream)
    {
        using var sha256Hash = SHA256.Create();
        stream.Position = 0;
        var hashValue = await sha256Hash.ComputeHashAsync(stream);
        return Convert.ToHexString(hashValue);
    }
    
    private async Task<string> GetContentString(Stream stream)
    {
        using var reader = new StreamReader(stream);
        
        stream.Position = 0;
        return await reader.ReadToEndAsync();
    }
    
    private async Task<Result<FileProcessedDto>> ProcessReindexAsync(IndexedPath entryPath, FileData file,
        string contentHash)
    {
        var linkedPaths = await indexedPathRepository.GetPathsLinkedToContentAsync(entryPath.HashedContentId);
        if (linkedPaths.Count() > 1)
        {
            await indexedPathRepository.DeleteAsync(entryPath);
            var removePathFromIndex =
                await RemovePathFromIndexAsync(entryPath.HashedContentId.ToString(), entryPath.FilePath);
            if (!removePathFromIndex)
            {
               return await RollbackPathAsync(entryPath, AppErrors.FileDeletionFailed);
            }
            return await ProcessFullFile(file, contentHash); 
        }

        var hashedContent = await hashedContentRepository.GetByIdAsync(entryPath.HashedContentId);
        if (hashedContent is null)
            return AppErrors.FileProcessingFailed;
        var updated = hashedContent with { ContentHash = contentHash };
        
        await hashedContentRepository.UpdateAsync(updated);
        var updatedPath = entryPath with { LastWriteTime = File.GetLastWriteTime(file.FilePath) };
        await indexedPathRepository.UpdateAsync(updatedPath);
        using var stream = File.OpenRead(file.FilePath);
        var textContent = await GetContentString(stream);

        var esFile = FileDocument.Create([entryPath.FilePath], textContent, hashedContent.Id.ToString());

        var indexed = await AddFileToIndex(esFile);
        if (indexed is null)
        {
            await hashedContentRepository.UpdateAsync(hashedContent);
            await indexedPathRepository.UpdateAsync(entryPath);
            return AppErrors.IndexFailed;
        }
        return FileProcessedDto.FromIndexedPath(updatedPath);
    }

    private async Task<bool> RemovePathFromIndexAsync(string contentId, string path)
    {
        try
        {
            await esRepository.DeletePathAsync(contentId, path);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing file path {FilePath} from index", path);
            return false;
        }
    }

}
