using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;

namespace FileSearch.Core.Services.Interfaces;

public interface IFilesearchService
{
    Task<Result<IEnumerable<FilesearchDto>>> SearchFilesAsync(string searchString);
}