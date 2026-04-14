using FileSearch.Core.Models;

namespace FileSearch.Core.DTOs;

public record FileProcessedDto
{
    public Guid Id { get; init; }
    public string FileName { get; init; }
    public DateTime ProcessedAt { get; init; }

    public static FileProcessedDto FromTitle(Title title) => 
        new () {
            Id = title.Id,
            FileName = title.TitleName,
            ProcessedAt = DateTime.UtcNow
        };
    
}