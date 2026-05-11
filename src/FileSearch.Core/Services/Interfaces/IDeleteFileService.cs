using FileSearch.Core.Errors;

namespace FileSearch.Core.Services.Interfaces;

public interface IDeleteFileService
{
    Task<Result> DeleteFileAsync(string path);
}