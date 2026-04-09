namespace FileSearch.Core.Services;

public interface IFilesearchService
{
    Task<Result<IEnumerable<FilesearchDto>>> SearchFilesAsync(string searchString);
}