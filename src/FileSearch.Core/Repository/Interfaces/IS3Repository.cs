using Amazon.S3.Model;
using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface IS3Repository
{
    Task<string> UploadAsync(FileData file, Guid id);
    Task DeleteAsync(string key);
    string GeneratePresignedUrl(string key);
    Task<IEnumerable<S3Object>> ListFilesByPrefixAsync(string prefix);
    Task<bool> TryHandleMoveFileAsync(string oldKey, string newKey);
    Task<Stream> GetFileContentAsync(string key);
}