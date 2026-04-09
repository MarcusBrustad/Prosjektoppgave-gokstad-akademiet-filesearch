namespace FileSearch.Api.Repository.Interfaces;

public interface IS3Repository
{
    Task<string> UploadAsync(IFormFile file);
    Task DeleteAsync(string key);
    Task<string> GeneratePresignedUrlAsync(string key);
}