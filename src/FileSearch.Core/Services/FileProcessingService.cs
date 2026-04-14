using System.Security.Cryptography;
using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;

namespace FileSearch.Core.Services;

public class FileProcessingService(
    IHashedContentRepository hashedContentRepository,
    IElasticsearchFileRepository esRepository,
    ITitleRepository titleRepository)
    : IFileProcessingService
{
    public async Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(FileData file)
    {
        var contentHash = await HashContent(file.ContentStream);
        
        var existingContent = await hashedContentRepository.GetHashedContentByHash(contentHash);
        if (existingContent is not null)
        {
            return await ProcessOnlyTitle(existingContent, file);
        }

        return await ProcessFullFile(file, contentHash);
    }


    private async Task<Result<FileProcessedDto>> ProcessFullFile(FileData file, string contentHash)
    {
        var textContent = await GetContentString(file.ContentStream);
        
        var hashedContent = await AddHashedContentToDb(contentHash, "placeholder");
        if (hashedContent is null)
            return AppErrors.FileProcessingFailed;
        
        var title = await AddTitleToDb(file.FileName, hashedContent.Id);
        if (title is null)
        {
            await DeleteFullFile(hashedContent, null);
            return AppErrors.FileProcessingFailed;
        }
        
        var esFile = FileDocument.Create(
            [title.TitleName], "placeholder", 
            textContent, contentHash, null);
        var indexed = await AddFileToIndex(esFile);
        if (indexed is null)
        {
            await DeleteFullFile(hashedContent, title);
            return AppErrors.IndexFailed;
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
            await DeleteTitlesWhereAdded(addedTitle);
            return AppErrors.IndexFailed;
        }
        return FileProcessedDto.FromTitle(addedTitle);
    }
    

    private async Task<Title?> AddTitleToDb(string fileName, Guid hashedContentId)
    {
        var titleData = Title.Create(fileName, hashedContentId);
        return await titleRepository.CreateAsync(titleData);
    }
    

    private async Task<HashedContent?> AddHashedContentToDb(string contentHash, string bucketPath)
    {
        var hashedContentData = HashedContent.Create(contentHash, bucketPath);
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
        await titleRepository.DeleteAsync(title);
        try
        {
            await esRepository.DeleteTitleAsync(title.TitleName);
        }
        catch (Exception)
        {
            return false;
        }
        
        //TODO: Delete from bucket
        return true;
    }

    private async Task DeleteFullFile(HashedContent? hashedContent, Title? title)
    {
        if (title is not null)
            await titleRepository.DeleteAsync(title);
        
        if (hashedContent is not null)
            await hashedContentRepository.DeleteAsync(hashedContent);
        
        //TODO: Delete from bucket when finished implementing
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