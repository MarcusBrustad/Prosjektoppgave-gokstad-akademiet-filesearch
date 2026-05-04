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
        {
            var preview = r.Document.Content is { Length: > 0 }
                ? r.Document.Content[..Math.Min(300, r.Document.Content.Length)].Trim()
                : null;

            return FilesearchDto.FromSearchResult(
                [..r.Document.FilePaths],
                [..r.Highlights.SelectMany(p => p.Parts)],
                preview);
        }).ToList();
    }
}