using FileSearch.Core.Models;

namespace FileSearch.Core.DTOs;

public record FileProcessedDto
{
    public string FilePath { get; init; }
    public DateTime ProcessedAt { get; init; }

    private FileProcessedDto(IndexedPath indexedPath)
    {
        FilePath = indexedPath.FilePath;
        ProcessedAt = DateTime.UtcNow;
    }
    
    private FileProcessedDto(string filePath)
    {
        FilePath = filePath;
        ProcessedAt = DateTime.UtcNow;
    }
    
    public static FileProcessedDto Unchanged(string filePath) => new(filePath);

    public static FileProcessedDto FromIndexedPath(IndexedPath indexedPath) =>
        new(indexedPath);
}
