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
        var hashValue = sha256Hash.ComputeHash(contentStream);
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

            return FileProcessedDto.FromTitle(addedTitle);
        }

        var hashedContentData = HashedContent.Create(contentHash, "placeholder");

        throw new NotImplementedException();

    }
}