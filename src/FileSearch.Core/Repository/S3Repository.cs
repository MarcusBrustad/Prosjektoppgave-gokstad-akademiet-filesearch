using Amazon.S3;
using Amazon.S3.Model;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;

namespace FileSearch.Core.Repository;

public class S3Repository(AmazonS3Client client, string bucketName) : IS3Repository
{
    public async Task<string> UploadAsync(FileData file, Guid id)
    {
        var key = id.ToString();

        var request = new PutObjectRequest
        {
            BucketName = bucketName,
            Key = key,
            InputStream = file.ContentStream,
            ContentType = file.ContentType
        };

        await client.PutObjectAsync(request);

        return key;
    }

    public async Task DeleteAsync(string key)
    {
        await client.DeleteObjectAsync(bucketName, key);
    }

    public string GeneratePresignedUrl(string key)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucketName,
            Key = key,
            Expires = DateTime.UtcNow.AddHours(1),
            Verb = HttpVerb.GET
        };
        return client.GetPreSignedURL(request); 
    }

    public async Task<IEnumerable<S3Object>> ListFilesByPrefixAsync(string prefix)
    {
        throw new NotImplementedException();
    }

    public async Task<bool> TryHandleMoveFileAsync(string oldKey, string newKey)
    {
        throw new NotImplementedException();
    }

    public async Task<Stream> GetFileContentAsync(string key)
    {
        throw new NotImplementedException();
    }
}