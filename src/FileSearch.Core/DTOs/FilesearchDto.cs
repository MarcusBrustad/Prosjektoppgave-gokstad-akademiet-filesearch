namespace FileSearch.Core.DTOs;

public record FilesearchDto
{
    public HashSet<string> Paths { get; init; }
    public List<string> Highlights { get; init; }
    public string? ContentPreview { get; init; }

    private FilesearchDto(HashSet<string> paths, List<string> highlights, string? contentPreview)
    {
        Paths = paths;
        Highlights = highlights;
        ContentPreview = contentPreview;
    }

    public static FilesearchDto FromSearchResult(HashSet<string> paths, List<string> highlights, string? contentPreview) =>
        new(paths, highlights, contentPreview);

}