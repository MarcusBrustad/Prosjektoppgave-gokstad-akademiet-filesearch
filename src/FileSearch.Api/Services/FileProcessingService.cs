using System.Security.Cryptography;
using FileSearch.Api.DTOs;
using FileSearch.Api.Errors;
using FileSearch.Api.Models;
using FileSearch.Api.Repository.Interfaces;

namespace FileSearch.Api.Services;

public class FileProcessingService(
    IHashedContentRepository hashedContentRepository,
    IFileRepository fileRepository,
    ITitleRepository titleRepository)
    : IFileProcessingService
{
    
    public async Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(IFormFile file)
    {
        var contentStream = file.OpenReadStream();
        
        using var sha256Hash = SHA256.Create();
        contentStream.Position = 0;
        var hashValue = await sha256Hash.ComputeHashAsync(contentStream);
        var contentHash = Convert.ToHexString(hashValue);
        
        var existingContent = await hashedContentRepository.GetHashedContentByHash(contentHash);
        if (existingContent is not null)
        {
            var linkedTitles = await titleRepository.
                GetTitlesLinkedToContentAsync(existingContent.Id);
            if (linkedTitles.Any(t => t.TitleName == file.FileName))
                return AppErrors.DuplicateFile;
            
            var titleData = Title.Create(file.FileName, existingContent.Id);
            var addedTitle = await titleRepository.CreateAsync(titleData);

            try
            {
                await fileRepository.AddTitleAsync(contentHash, addedTitle.TitleName);
            }
            catch (Exception ex)
            {
                await titleRepository.DeleteAsync(addedTitle);
                return AppErrors.IndexFailed;
                // TODO: Compensating operation if deleteasync fails. To ensure data consistency across systems. 
            }

            return FileProcessedDto.FromTitle(addedTitle);
        }

        contentStream.Position = 0;
        using var reader = new StreamReader(contentStream);
        var textContent = await reader.ReadToEndAsync();

        var hashedContentData = HashedContent.Create(contentHash, "placeholder");
        var title = Title.Create(file.FileName, hashedContentData.Id);
        
        var esFile = FileDocument.Create(
            [title.TitleName], 
            "placeholder", 
            textContent, 
            contentHash, 
            null);

        var addedHashedContent = await hashedContentRepository.CreateAsync(hashedContentData);
        var addedTitleFull = await titleRepository.CreateAsync(title);

        await fileRepository.IndexFileAsync(esFile);

        return FileProcessedDto.FromTitle(addedTitleFull);
        
    }
}