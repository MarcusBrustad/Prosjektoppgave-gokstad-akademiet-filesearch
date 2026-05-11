namespace Filesearch.Domain.Models;

public record IndexedPath : IEntity
{
    public Guid  Id { get; init; }
    public string FilePath { get; init; }
    public DateTime LastWriteTime { get; init; }
    
    
    public Guid HashedContentId { get; init; }
    public HashedContent? HashedContent { get; set; }
    
    private IndexedPath() { }

    private IndexedPath(string filePath, DateTime lastWriteTime, Guid hashedContentId)
    {
        Id = Guid.NewGuid();
        FilePath = filePath;
        LastWriteTime = lastWriteTime;
        HashedContentId = hashedContentId;
    }

    public static IndexedPath Create(string titleName, DateTime lastWriteTime, Guid contentId) 
        => new(titleName, lastWriteTime, contentId); 
}