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
    IS3Repository s3Repository,
    ILogger<FileProcessingService> logger)
    : IFileProcessingService
{
    // TODO: Se på å bruke transaction
    public async Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(FileData file)
    {
        try
        {
            var contentHash = await HashContent(file.ContentStream);

            var existingContent = await hashedContentRepository.GetHashedContentByHash(contentHash);
            if (existingContent is not null)
            {
                return await ProcessOnlyTitle(existingContent, file);
            }

            return await ProcessFullFile(file, contentHash);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing file {File}", file.FileName);
            return AppErrors.FileProcessingFailed;
        }
        
    }

    private async Task<Result<FileProcessedDto>> ProcessFullFile(FileData file, string contentHash)
    {
        var fileName = file.FileName;
        var textContent = await GetContentString(file.ContentStream);
        var hashedContent = await AddHashedContentToDb(contentHash);
        
        var title = await AddTitleToDb(fileName, hashedContent.Id);
        if (title is null)
            return await RollbackFullFileAsync(hashedContent, fileName, AppErrors.FileProcessingFailed);
        
        var s3Key = await AddFileToBucket(file, hashedContent.Id);
        if (s3Key is null)
            return await RollbackFullFileAsync(hashedContent, fileName, AppErrors.FileProcessingFailed, title);
        
        var esFile = FileDocument.Create([fileName], textContent, contentHash, hashedContent.Id.ToString());
        var indexed = await AddFileToIndex(esFile);
        if (indexed is null)
            return await RollbackFullFileAsync(hashedContent, fileName, AppErrors.IndexFailed, title, s3Key);
        
        return FileProcessedDto.FromIndexedPath(title);
    }
    
    private async Task<Result<FileProcessedDto>> ProcessOnlyTitle(HashedContent hashedContent, FileData file)
    {
        var linkedTitles = await indexedPathRepository.GetPathsLinkedToContentAsync(hashedContent.Id);
        if (linkedTitles.Any(t => t.FilePath == file.FileName))
            return AppErrors.DuplicateFile;

        var addedTitle = await AddTitleToDb(file.FileName, hashedContent.Id);
        if (addedTitle is null)
            return AppErrors.FileProcessingFailed;

        var titleAddedToIndex = await AddTitleToIndexedFile($"{hashedContent.Id}",
            addedTitle.FilePath);
        if (!titleAddedToIndex)
            return await RollbackTitleAsync(addedTitle, AppErrors.IndexFailed);

        return FileProcessedDto.FromIndexedPath(addedTitle);
    }

    private async Task<IndexedPath?> AddTitleToDb(string fileName, Guid hashedContentId)
    {
        try
        {
            var titleData = IndexedPath.Create(fileName, hashedContentId);
            return await indexedPathRepository.CreateAsync(titleData);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing file {FileName}", fileName);
            return null;
        }
    }

    private async Task<HashedContent> AddHashedContentToDb(string contentHash)
    {
        var hashedContentData = HashedContent.Create(contentHash);
        return await hashedContentRepository.CreateAsync(hashedContentData);
    }

    private async Task<bool> AddTitleToIndexedFile(string hashedContentId, string titleName)
    {
        try
        {
            await esRepository.AddPathAsync(hashedContentId, titleName);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error adding title {FilePath} to index", titleName);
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
        HashedContent hashedContent, string fileName, Result<FileProcessedDto> failureResult,
        IndexedPath? title = null, string? s3Key = null)
    {
        var deleted = await DeleteFullFile(hashedContent, title, s3Key);
        if (!deleted)
            logger.LogError("Rollback failed for file {FileName}", fileName);
        return deleted ? failureResult : AppErrors.RollbackFailed;
    }

    private async Task<Result<FileProcessedDto>> RollbackTitleAsync(
        IndexedPath indexedPath, Result<FileProcessedDto> failureResult)
    {
        var deleted = await DeleteTitlesWhereAdded(indexedPath);
        if (!deleted)
            logger.LogError("Rollback failed for indexedPath {FilePath}", indexedPath.FilePath);
        return deleted ? failureResult : AppErrors.RollbackFailed;
    }

    private async Task<bool> DeleteTitlesWhereAdded(IndexedPath indexedPath)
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

    private async Task<bool> DeleteFullFile(HashedContent hashedContent, IndexedPath? title = null, string? s3Key = null)
    {
        try
        {
            if (title is not null)
                await indexedPathRepository.DeleteAsync(title);

            await hashedContentRepository.DeleteAsync(hashedContent);

            if (s3Key is not null)
                await s3Repository.DeleteAsync(s3Key);

            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    
    private async Task<string?> AddFileToBucket(FileData file, Guid contentId)
    {
        try
        {
            return await s3Repository.UploadAsync(file, contentId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error uploading file {FileName} to bucket", file.FileName);
            return null;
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
}