using FileSearch.Core.Models;

namespace FileSearch.Core.DTOs;

public record FileProcessedDto
{
    public Guid Id { get; init; }
    public string FilePath { get; init; }
    public DateTime ProcessedAt { get; init; }

    private FileProcessedDto(IndexedPath indexedPath)
    {
        Id = indexedPath.Id;
        FilePath = indexedPath.FilePath;
        ProcessedAt = DateTime.UtcNow;
    }

    public static FileProcessedDto FromIndexedPath(IndexedPath indexedPath) =>
        new(indexedPath);
}