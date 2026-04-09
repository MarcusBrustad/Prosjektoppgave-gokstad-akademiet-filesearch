namespace FileSearch.Core.Services;

public class FilesearchService(IFileRepository fileRepo) : IFilesearchService
{
    public async Task<Result<IEnumerable<FilesearchDto>>> SearchFilesAsync(string searchString)
    {
        var results = await fileRepo.SearchAsync(searchString);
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