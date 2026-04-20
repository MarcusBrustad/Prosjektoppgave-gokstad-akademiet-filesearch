using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;

namespace FileSearch.Core.Services;

public class FilesearchService(IElasticsearchFileRepository elasticsearchFileRepo) : IFilesearchService
{
    public async Task<Result<IEnumerable<FilesearchDto>>> SearchFilesAsync(string searchString)
    {
        var results = await elasticsearchFileRepo.SearchAsync(searchString);
        return results.Select(r => 
            FilesearchDto.FromSearchResult(
                [..r.Document.Titles],
                r.Document.S3Key,
                [..r.Highlights
                    .SelectMany(p => p
                        .Parts)])
            ).ToList();
    }
}