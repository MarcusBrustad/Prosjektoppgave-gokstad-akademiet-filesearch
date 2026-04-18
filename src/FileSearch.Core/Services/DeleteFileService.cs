using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace FileSearch.Core.Services;

public class DeleteFileService(
    IHashedContentRepository hashedContentRepo,
    ITitleRepository titleRepo,
    IS3Repository s3Repo,
    IElasticsearchFileRepository esRepo,
    ILogger<DeleteFileService> logger) : IDeleteFileService
{
    public async Task<Result> DeleteTitle(string s3Key, string fileName)
    {
        var contentId = ParseFileId(s3Key);
        if (contentId == null)
            return AppErrors.InvalidKey;
        var (content, linkedTitles) =  await GetContentAndLinkedTitles(s3Key);
        
    }

    public async Task<Result> DeleteFile(string s3Key)
    {
        var maybeId = ParseFileId(s3Key);
        if (maybeId is not Guid contentId)
            return AppErrors.InvalidKey;
        var (content, linkedTitles) =  await GetContentAndLinkedTitles(contentId);
    }

    private async Task<(HashedContent, IEnumerable<Title>)?> GetContentAndLinkedTitles(Guid contentId)
    {
        var content = await hashedContentRepo.GetByIdAsync(contentId);
        if (content is null)
            return null;
        var linkedTitles = await titleRepo.GetTitlesLinkedToContentAsync(contentId);
        if (!linkedTitles.Any())
            return null;
        return (content, linkedTitles);

    }

    private Guid? ParseFileId(string s3Key) => Guid.TryParse(s3Key, out Guid result) ? result : null;
}