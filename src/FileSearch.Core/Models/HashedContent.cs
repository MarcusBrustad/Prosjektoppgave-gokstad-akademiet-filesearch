namespace FileSearch.Core.Models;

public record HashedContent : IEntity
{
    public Guid Id { get; init; }
    public string ContentHash { get; init; } =  string.Empty;
    public string BucketPath { get; init; } = string.Empty;
    
    public ICollection<Title> Titles { get; set; } = new HashSet<Title>();

    private HashedContent(string contentHash, string buckedPath)
    {
        Id = Guid.NewGuid();
        ContentHash = contentHash;
        BucketPath = buckedPath;
    }
    
    public static HashedContent Create(string contentHash, string bucketPath) 
        => new (contentHash, bucketPath);
    
}