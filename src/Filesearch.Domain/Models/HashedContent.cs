namespace Filesearch.Domain.Models;

public record HashedContent : IEntity
{
    public Guid Id { get; init; }
    public string ContentHash { get; init; }
    
    public ICollection<IndexedPath> LinkedPaths { get; set; } = new HashSet<IndexedPath>();
    
    private HashedContent() { }

    private HashedContent(string contentHash)
    {
        Id = Guid.NewGuid();
        ContentHash = contentHash;
    }
    
    public static HashedContent Create(string contentHash) 
        => new (contentHash);
}