using System.Security.Cryptography;
using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class FileProcessingService(
    IHashedContentRepository hashedContentRepository,
    IElasticsearchFileRepository esRepository,
    ITitleRepository titleRepository,
    IS3Repository s3Repository,
    ILogger<FileProcessingService> logger)
    : IFileProcessingService
{
    public async Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(FileData file)
    {
        try
        {
            var contentHash = await HashContent(file.ContentStream);
            //TODO: Add hash validation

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
        var textContent = await GetContentString(file.ContentStream);
        
        var hashedContent = await AddHashedContentToDb(contentHash);
        
        var s3Key = await s3Repository.UploadAsync(file, hashedContent.Id);
        
        var title = await AddTitleToDb(file.FileName, hashedContent.Id);
        if (title is null)
        {
            var deleted = await DeleteFullFile(hashedContent, null, null);
            if (!deleted)
                logger.LogError("Rollback failed after title creation failure for hash {ContentHash}", hashedContent.Id);
            return deleted ? AppErrors.FileProcessingFailed : AppErrors.RollbackFailed;
        }


        var esFile = FileDocument.Create(
            [title.TitleName], 
            textContent, contentHash, hashedContent.Id.ToString());
        var indexed = await AddFileToIndex(esFile);
        if (indexed is null)
        {
            var deleted = await DeleteFullFile(hashedContent, title);
            if (!deleted)
                logger.LogError("Rollback failed after indexing failure for hash {ContentHash} - system may be in inconsistent state", hashedContent.Id);
            return deleted ? AppErrors.IndexFailed : AppErrors.RollbackFailed;
        }
        
        return FileProcessedDto.FromTitle(title);
    }
    
    
    private async Task<Result<FileProcessedDto>> ProcessOnlyTitle(HashedContent hashedContent, FileData file)
    {
        // Add to db if unique
        var linkedTitles = await titleRepository.
            GetTitlesLinkedToContentAsync(hashedContent.Id);
        if (linkedTitles.Any(t => t.TitleName == file.FileName))
            return AppErrors.DuplicateFile;
        var addedTitle = await AddTitleToDb(file.FileName, hashedContent.Id);
        if (addedTitle is null)
            return AppErrors.FileProcessingFailed;
        
        // Add to index
        var titleAddedToIndex = await AddTitleToIndexedFile(hashedContent.ContentHash, addedTitle.TitleName);
        if (!titleAddedToIndex)
        {
            var deleted = await DeleteTitlesWhereAdded(addedTitle);
            if (!deleted)
                logger.LogError("Rollback failed after indexing failure for title {TitleName}", addedTitle.Id);
            return deleted ? AppErrors.IndexFailed : AppErrors.RollbackFailed;
        }
        return FileProcessedDto.FromTitle(addedTitle);
    }
    

    private async Task<Title?> AddTitleToDb(string fileName, Guid hashedContentId)
    {
        try
        {
            var titleData = Title.Create(fileName, hashedContentId);
            return await titleRepository.CreateAsync(titleData);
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
    

    private async Task<bool> AddTitleToIndexedFile(string contentHash, string titleName)
    {
        try
        {
            await esRepository.AddTitleAsync(contentHash, titleName);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
    

    private async Task<FileDocument?> AddFileToIndex(FileDocument file)
    {
        return await esRepository.IndexFileAsync(file);
    }
    

    private async Task<bool> DeleteTitlesWhereAdded(Title title)
    {
        try
        {
            await titleRepository.DeleteAsync(title);
            await esRepository.DeleteTitleAsync(title.TitleName);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private async Task<bool> DeleteFullFile(HashedContent? hashedContent = null, Title? title = null,
        string? s3Key = null)
    {
        try
        {
            if (title is not null)
                await titleRepository.DeleteAsync(title);

            if (hashedContent is not null)
            {
                await hashedContentRepository.DeleteAsync(hashedContent);
                if (s3Key is not null)
                    await s3Repository.DeleteAsync(s3Key);
            }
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
    
    
}