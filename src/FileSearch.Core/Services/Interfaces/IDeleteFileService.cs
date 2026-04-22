using FileSearch.Core.Errors;

namespace FileSearch.Core.Services.Interfaces;

public interface IDeleteFileService
{
    Task<Result> DeleteFilePathAsync(string s3Key, string path);
    Task<Result> DeleteFileAsync(string s3Key);
}