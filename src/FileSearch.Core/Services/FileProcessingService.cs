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
    INotIndexedPathRepository notIndexedPathRepository,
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
                if (entryPath.LastWriteTime == File.GetLastWriteTimeUtc(file.FilePath))
                    return FileProcessedDto.Unchanged(file.FilePath);
                
                using var stream = File.OpenRead(file.FilePath);
                
                var contentHash = await HashContentAsync(stream);
                var existingHash = await hashedContentRepository.GetByIdAsync(entryPath.HashedContentId);
                
                if (existingHash?.ContentHash != contentHash)
                    return await ProcessReindexAsync(entryPath, file, contentHash);
                
                var updatedPath = entryPath with { LastWriteTime = File.GetLastWriteTimeUtc(file.FilePath) };
                await indexedPathRepository.UpdateAsync(updatedPath);
                return FileProcessedDto.FromIndexedPath(updatedPath);
            }
            
            using var newStream = File.OpenRead(file.FilePath);
            var newContentHash = await HashContentAsync(newStream);

            var existingContent = await hashedContentRepository.GetHashedContentByHash(newContentHash);
            if (existingContent is not null)
                return await ProcessOnlyPathAsync(existingContent, file);
            
            return await ProcessFullFileAsync(file, newContentHash);
        
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing file {File}", file.FilePath);
            await FileNotIndexedAsync(file.FilePath, NotIndexedPathType.File, FailureReason.FileProcessingFailed);
            return AppErrors.FileProcessingFailed;
        }
    }


    private async Task<Result<FileProcessedDto>> ProcessFullFileAsync(FileData file, string contentHash)
    {
        using var stream = File.OpenRead(file.FilePath);
        var textContent = await GetContentStringAsync(stream);
        var hashedContent = await AddHashedContentToDbAsync(contentHash);
        
        var indexedPath= await AddFilePathToDbAsync(file.FilePath, File.GetLastWriteTimeUtc(file.FilePath), hashedContent.Id);
        if (indexedPath is null)
        {
            await FileNotIndexedAsync(file.FilePath, NotIndexedPathType.File, 
                FailureReason.FileProcessingFailed);
            return await RollbackFullFileAsync(hashedContent, AppErrors.FileProcessingFailed);
        }
        
        var esFile = FileDocument.Create([file.FilePath], textContent, hashedContent.Id.ToString());        
        var indexed = await AddFileToIndexAsync(esFile);
        if (indexed is null)
        {
            await FileNotIndexedAsync(file.FilePath, NotIndexedPathType.File, FailureReason.IndexFailed);
            return await RollbackFullFileAsync(hashedContent, AppErrors.IndexFailed, indexedPath);
        }   
        return FileProcessedDto.FromIndexedPath(indexedPath);
    }
    
    private async Task<Result<FileProcessedDto>> ProcessOnlyPathAsync(HashedContent hashedContent, FileData file)
    {
        var linkedPaths = await indexedPathRepository.GetPathsLinkedToContentAsync(hashedContent.Id);
        if (linkedPaths.Any(t => t.FilePath == file.FilePath))
            return AppErrors.DuplicateFile;

        var addedPath = await AddFilePathToDbAsync(file.FilePath, File.GetLastWriteTimeUtc(file.FilePath),hashedContent.Id);
        if (addedPath is null)
        {
            await FileNotIndexedAsync(file.FilePath, NotIndexedPathType.File, 
                FailureReason.FileProcessingFailed);
            return AppErrors.FileProcessingFailed;
        }
        var pathAddedToIndex = await AddPathToIndexedFileAsync($"{hashedContent.Id}",
            addedPath.FilePath);
        if (!pathAddedToIndex)
        {
            await FileNotIndexedAsync(addedPath.FilePath, NotIndexedPathType.File, FailureReason.IndexFailed);
            return await RollbackPathAsync(addedPath, AppErrors.IndexFailed);
        }

        return FileProcessedDto.FromIndexedPath(addedPath);
    }

    private async Task<IndexedPath?> AddFilePathToDbAsync(string filePath, DateTime lastWriteTime, Guid hashedContentId)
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

    public async Task<NotIndexedPath?> FileNotIndexedAsync(string filePath, NotIndexedPathType type, FailureReason reason)
    {
        try
        {
            var pathData = NotIndexedPath.Create(filePath, type, reason);
            return await notIndexedPathRepository.CreateAsync(pathData);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing file {FileName}", filePath);
            return null;
        }
    }

    private async Task<HashedContent> AddHashedContentToDbAsync(string contentHash)
    {
        var hashedContentData = HashedContent.Create(contentHash);
        return await hashedContentRepository.CreateAsync(hashedContentData);
    }

    private async Task<bool> AddPathToIndexedFileAsync(string hashedContentId, string newPath)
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

    private async Task<FileDocument?> AddFileToIndexAsync(FileDocument file)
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
        var deleted = await DeleteFullFileAsync(hashedContent, filePath);
        if (!deleted)
        {
            logger.LogError("Rollback failed for file {FileName}", filePath);
            if (filePath != null)
                await FileNotIndexedAsync(filePath.FilePath, NotIndexedPathType.File,
                    FailureReason.RollbackFailed);
        }
        return deleted ? failureResult : AppErrors.RollbackFailed;
    }

    private async Task<Result<FileProcessedDto>> RollbackPathAsync(
        IndexedPath indexedPath, Result<FileProcessedDto> failureResult)
    {
        var deleted = await DeletePathsWhereAddedAsync(indexedPath);
        if (!deleted)
        {
            logger.LogError("Rollback failed for indexedPath {FilePath}", indexedPath.FilePath);
            await FileNotIndexedAsync(indexedPath.FilePath, NotIndexedPathType.File, FailureReason.RollbackFailed);
        }        
        return deleted ? failureResult : AppErrors.RollbackFailed;
    }

    private async Task<bool> DeletePathsWhereAddedAsync(IndexedPath indexedPath)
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

    private async Task<bool> DeleteFullFileAsync(HashedContent hashedContent, IndexedPath? filePath = null)
    {
        try
        {
            if (filePath != null)
                await indexedPathRepository.DeleteAsync(filePath);

            await hashedContentRepository.DeleteAsync(hashedContent);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    
    private async Task<string> HashContentAsync(Stream stream)
    {
        using var sha256Hash = SHA256.Create();
        stream.Position = 0;
        var hashValue = await sha256Hash.ComputeHashAsync(stream);
        return Convert.ToHexString(hashValue);
    }
    
    private async Task<string> GetContentStringAsync(Stream stream)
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
                await FileNotIndexedAsync(entryPath.FilePath, NotIndexedPathType.File,
                    FailureReason.FileDeletionFailed);
                await indexedPathRepository.CreateAsync(entryPath);
                return AppErrors.FileDeletionFailed;
            }
            return await ProcessFullFileAsync(file, contentHash); 
        }
        var hashedContent = await hashedContentRepository.GetByIdAsync(entryPath.HashedContentId);
        if (hashedContent is null)
        {
            await FileNotIndexedAsync(entryPath.FilePath, NotIndexedPathType.File, 
                FailureReason.FileProcessingFailed);
            return AppErrors.FileProcessingFailed;
        }
        var updated = hashedContent with { ContentHash = contentHash };
        
        await hashedContentRepository.UpdateAsync(updated);
        var updatedPath = entryPath with { LastWriteTime = File.GetLastWriteTimeUtc(file.FilePath) };
        await indexedPathRepository.UpdateAsync(updatedPath);
        using var stream = File.OpenRead(file.FilePath);
        var textContent = await GetContentStringAsync(stream);

        var esFile = FileDocument.Create([entryPath.FilePath], textContent, hashedContent.Id.ToString());

        var indexed = await AddFileToIndexAsync(esFile);
        if (indexed != null)
            return FileProcessedDto.FromIndexedPath(updatedPath);
        
        await hashedContentRepository.UpdateAsync(hashedContent);
        await indexedPathRepository.UpdateAsync(entryPath);
        await FileNotIndexedAsync(entryPath.FilePath, NotIndexedPathType.File, FailureReason.IndexFailed);
        return AppErrors.IndexFailed;
        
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
