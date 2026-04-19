using FileSearch.Core.Errors;

namespace FileSearch.Core.Services.Interfaces;

public interface IDeleteFileService
{
    Task<Result> DeleteTitleAsync(string s3Key, string fileName);
    Task<Result> DeleteFileAsync(string s3Key);
}