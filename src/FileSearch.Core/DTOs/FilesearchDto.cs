namespace FileSearch.Core.DTOs;

public record FilesearchDto
{
    public HashSet<string> Paths { get; init; }
    public List<string> Highlights { get; init; }

    private FilesearchDto(HashSet<string> paths, List<string> highlights)
    {
        Paths = paths;
        Highlights = highlights;
    }

    public static FilesearchDto FromSearchResult(HashSet<string> paths, List<string> highlights) =>
        new(paths, highlights);

}