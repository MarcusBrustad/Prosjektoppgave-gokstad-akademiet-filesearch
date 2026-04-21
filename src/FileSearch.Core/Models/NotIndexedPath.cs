namespace FileSearch.Core.Models;

public class NotIndexedPath : IEntity
{
    public Guid Id { get; init; }
    public string FilePath { get; init; }
    
    public NotIndexedPath() { }
    
    private NotIndexedPath(string filePath)
    {
        Id = Guid.NewGuid();
        FilePath = filePath;
    }
    
    public static NotIndexedPath Create(string filePath) => new(filePath);
    
}