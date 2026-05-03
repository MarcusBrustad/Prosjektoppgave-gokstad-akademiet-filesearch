using FileSearch.Core.Models;

namespace FileSearch.Core.Configuration;

public class IndexingOptions
{
    public const string SectionName = "IndexingOptions";
    
    public string RootDirectory { get; set; } = string.Empty;
    public bool IncludeSubDirectories { get; set; } = true;
    public int IndexInterval { get; set; } = 30;
    public HashSet<string> TargetExtensions { get; set; } = [".txt", ".md"];

    public IndexingOptions() { }

    public static IndexingOptions FromEntity(IndexingOptionsEntity entity) => new()
    {
        RootDirectory = entity.RootDirectory,
        IncludeSubDirectories = entity.IncludeSubDirectories,
        IndexInterval = entity.IndexInterval,
        TargetExtensions = entity.TargetExtensions.Split(',').ToHashSet()
    };
}