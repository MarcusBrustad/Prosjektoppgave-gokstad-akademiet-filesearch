namespace FileSearch.Api.Models;

public record HashedContent
{
    public Guid Id { get; init; }
    public string ContentHash { get; init; } =  string.Empty;
    public string BucketPath { get; init; } = string.Empty;
    
    public ICollection<Title> Titles { get; init; } = new HashSet<Title>();
}