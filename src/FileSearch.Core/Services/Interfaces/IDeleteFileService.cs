using FileSearch.Core.Errors;

namespace FileSearch.Core.Services.Interfaces;

public interface IDeleteFileService
{
    Task<Result> DeleteTitle(string s3Key, string fileName);
    Task<Result> DeleteFile(string s3Key);
}