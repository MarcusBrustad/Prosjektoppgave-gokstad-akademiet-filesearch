namespace FileSearch.Core.DTOs;

public record FilesearchDto
{
    public HashSet<string> Titles { get; init; }
    public string? Path { get; init; }
    public List<string> Highlights { get; init; }

    private FilesearchDto(HashSet<string> titles, string? path, List<string> highlights)
    {
        Titles = titles;
        Path = path;
        Highlights = highlights;
    }

    public static FilesearchDto FromSearchResult(HashSet<string> titles, string? path, List<string> highlights) =>
        new(titles, path, highlights);

}