namespace FileSearch.Core.Models;

public enum NotIndexedPathType
{
    Directory,
    File
}
public class NotIndexedPath : IEntity
{
    public Guid Id { get; init; }
    public string FilePath { get; init; }
    public NotIndexedPathType Type { get; init; }
    
    private NotIndexedPath() { }
    
    private NotIndexedPath(string filePath,  NotIndexedPathType type)
    {
        Id = Guid.NewGuid();
        FilePath = filePath;
        Type = type;
    }
    
    public static NotIndexedPath Create(string filePath, NotIndexedPathType type) => new(filePath, type);
    
}