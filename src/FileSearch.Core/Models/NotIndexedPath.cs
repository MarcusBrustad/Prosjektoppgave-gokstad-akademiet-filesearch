namespace FileSearch.Core.Models;

public enum NotIndexedPathType
{
    File,
    Directory
}
public enum FailureReason
{
    FileProcessingFailed,
    FileDeletionFailed,
    IndexFailed,
    RollbackFailed,
    UnsupportedExtension,
    UnauthorizedAccess
}
public class NotIndexedPath : IEntity
{
    public Guid Id { get; init; }
    public string FilePath { get; init; }
    public NotIndexedPathType Type { get; init; }
    public FailureReason Reason { get; init; }
    
    private NotIndexedPath() { }
    
    private NotIndexedPath(string filePath, NotIndexedPathType type, FailureReason reason)
    {
        Id = Guid.NewGuid();
        FilePath = filePath;
        Type = NotIndexedPathType.File;
        Reason = reason;
    }
    
    public static NotIndexedPath Create(string filePath, NotIndexedPathType type, FailureReason reason) => new(filePath, type, reason);
    
}