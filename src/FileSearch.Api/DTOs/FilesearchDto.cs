namespace FileSearch.Api.DTOs;

public record FilesearchDto
{
    public HashSet<string> Titles { get; init; }
    public string Path { get; init; }
    public List<string> Highlights { get; init; }
}