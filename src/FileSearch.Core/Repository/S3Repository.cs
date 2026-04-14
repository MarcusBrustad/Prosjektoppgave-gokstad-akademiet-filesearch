using System.Net.Mime;
using Amazon.S3;
using Amazon.S3.Model;
using FileSearch.Api.Repository.Interfaces;

namespace FileSearch.Api.Repository;

public class S3Repository(AmazonS3Client client, string bucketName) : IS3Repository
{
    public async Task<string> UploadAsync(IFormFile file, Guid id)
    {
        var key = id.ToString();

        var request = new PutObjectRequest
        {
            BucketName = bucketName,
            Key = key,
            InputStream = file.OpenReadStream(),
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
}