using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface IS3Repository
{
    Task<string> UploadAsync(FileData file, Guid id);
    Task DeleteAsync(string key);
    string GeneratePresignedUrl(string key);
}