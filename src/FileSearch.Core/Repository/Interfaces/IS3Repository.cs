namespace FileSearch.Api.Repository.Interfaces;

public interface IS3Repository
{
    Task<string> UploadAsync(IFormFile file, Guid id);
    Task DeleteAsync(string key);
    string GeneratePresignedUrl(string key);
}