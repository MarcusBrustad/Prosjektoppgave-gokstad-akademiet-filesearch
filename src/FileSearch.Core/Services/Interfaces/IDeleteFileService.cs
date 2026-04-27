using FileSearch.Core.Errors;
using FileSearch.Core.Models;

namespace FileSearch.Core.Services.Interfaces;

public interface IDeleteFileService
{
    Task<Result> DeleteFileAsync(string path);
}