namespace FileSearch.Core.Models;

public record HashedContent : IEntity
{
    public Guid Id { get; init; }
    public string ContentHash { get; init; }
    public string BucketPath { get; init; } 
    
    public ICollection<Title> Titles { get; set; } = new HashSet<Title>();

    private HashedContent(Guid id, string contentHash, string bucketPath)
    {
        Id = id;
        ContentHash = contentHash;
        BucketPath = bucketPath;
    }

    public static HashedContent Create(string contentHash, string bucketPath)
        => new(contentHash, bucketPath);

    public HashedContent UpdateBucketPath(string bucketPath) => this with { BucketPath = bucketPath };
    
    public static HashedContent Create(string contentHash, string bucketPath) 
        => new (Guid.NewGuid(), contentHash, bucketPath);

    public static HashedContent Create(Guid id, string contentHash, string bucketPath)
        => new(id, contentHash, bucketPath);
}