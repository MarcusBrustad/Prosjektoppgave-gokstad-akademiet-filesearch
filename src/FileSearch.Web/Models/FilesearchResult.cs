namespace FileSearch.Web.Models;

public record FilesearchResult
{
    public List<string> Paths { get; init; } = [];
    public List<string> Highlights { get; init; } = [];
    public string? ContentPreview { get; init; }
}