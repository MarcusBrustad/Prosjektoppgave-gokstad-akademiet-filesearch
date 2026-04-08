using FileSearch.Api.DTOs;
using FileSearch.Api.Errors;

namespace FileSearch.Api.Services;

public interface IFilesearchService
{
    Task<Result<IEnumerable<FilesearchDto>>> SearchFilesAsync(string searchString);
}