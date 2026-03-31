namespace FileSearch.Api.DTOs;

public record FileProcessedDto
{
    public Guid Id { get; init; }
    public string FileName { get; init; }
    public DateTime ProcessedAt { get; init; }
}