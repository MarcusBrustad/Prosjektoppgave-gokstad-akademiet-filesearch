using FileSearch.Core.Models;

namespace FileSearch.Core.DTOs;

public record FileProcessedDto
{
    public Guid Id { get; init; }
    public string FileName { get; init; }
    public DateTime ProcessedAt { get; init; }

    private FileProcessedDto(IndexedPath indexedPath)
    {
        Id = indexedPath.Id;
        FileName = indexedPath.FilePath;
        ProcessedAt = DateTime.UtcNow;
    }

    public static FileProcessedDto FromTitle(IndexedPath indexedPath) =>
        new(indexedPath);
}