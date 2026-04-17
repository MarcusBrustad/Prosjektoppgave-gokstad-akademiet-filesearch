namespace FileSearch.Core.DTOs;

public record FilesearchDto
{
    public HashSet<string> Titles { get; init; }
    public string? S3Key { get; init; }
    public List<string> Highlights { get; init; }

    private FilesearchDto(HashSet<string> titles, string? s3Key, List<string> highlights)
    {
        Titles = titles;
        S3Key = s3Key;
        Highlights = highlights;
    }

    public static FilesearchDto FromSearchResult(HashSet<string> titles, string? s3Key, List<string> highlights) =>
        new(titles, s3Key, highlights);

}