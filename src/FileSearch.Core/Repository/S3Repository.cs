using Amazon.S3;
using FileSearch.Api.Repository.Interfaces;

namespace FileSearch.Api.Repository;

public class S3Repository(AmazonS3Client getRequiredService, string bucketName) : IS3Repository
{
    public async Task<string> UploadAsync(IFormFile file)
    {
        throw new NotImplementedException();
    }

    public async Task DeleteAsync(string key)
    {
        throw new NotImplementedException();
    }

    public async Task<string> GeneratePresignedUrlAsync(string key)
    {
        throw new NotImplementedException();
    }
}