using System.Security.Cryptography;
using FileSearch.Api.DTOs;
using FileSearch.Api.Errors;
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
        var contentHash = string.Empty;
        using (var sha256Hash = SHA256.Create())
        {
            contentStream.Position = 0;
            var hashValue = sha256Hash.ComputeHash(contentStream);
            contentHash = Convert.ToHexString(hashValue);
        }
        var existingContentHash = await hashedContentRepository.GetHashedContentByHash(contentHash);
        if (existingContentHash != null)
        {
            //TODO: Add check for title
        }

        throw new NotImplementedException();

    }
}