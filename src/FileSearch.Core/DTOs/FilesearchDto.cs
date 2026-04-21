namespace FileSearch.Core.DTOs;

public record FilesearchDto
{
    public HashSet<string> Titles { get; init; }
    public List<string> Highlights { get; init; }

    private FilesearchDto(HashSet<string> titles, List<string> highlights)
    {
        Titles = titles;
        Highlights = highlights;
    }

    public static FilesearchDto FromSearchResult(HashSet<string> titles, List<string> highlights) =>
        new(titles, highlights);

}