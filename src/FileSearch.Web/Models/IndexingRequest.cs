namespace FileSearch.Web.Models;

public record IndexingRequest
{
    public string RootDirectory { get; set; } = string.Empty;
    public bool IncludeSubDirectories { get; set; } = true;
    public int IndexInterval { get; set; } = 30;
    public HashSet<string> TargetExtensions { get; set; } = [".txt", ".md"];

}