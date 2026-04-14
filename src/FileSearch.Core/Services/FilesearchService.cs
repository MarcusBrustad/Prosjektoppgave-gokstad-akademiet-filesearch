using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;
using FileSearch.Core.Repository.Interfaces;

namespace FileSearch.Core.Services;

public class FilesearchService(IElasticsearchFileRepository elasticsearchFileRepo) : IFilesearchService
{
    public async Task<Result<IEnumerable<FilesearchDto>>> SearchFilesAsync(string searchString)
    {
        var results = await elasticsearchFileRepo.SearchAsync(searchString);
        return results.Select(r => 
            FilesearchDto.FromSearchResult(
                r.Document.Titles.ToHashSet(), 
                r.Document.FilePath, 
                r.Highlights
                    .SelectMany(p => p
                        .Parts).ToList())
            ).ToList();
    }
}