using FileSearch.Core.Models;

namespace FileSearch.Core.Configuration;

public class IndexingOptions
{
    public const string SectionName = "IndexingOptions";
    
    public string RootDirectory { get; set; } = string.Empty;
    public bool IncludeSubDirectories { get; set; } = true;
    public int IndexInterval { get; set; } = 30;
    public HashSet<string> TargetExtensions { get; set; } = [".txt", ".md"];

    private IndexingOptions(string rootDirectory, bool includeSubDirectories,
        int indexInterval, HashSet<string> targetExtensions)
    {
        RootDirectory = rootDirectory;
        IncludeSubDirectories = includeSubDirectories;
        IndexInterval = indexInterval;
        TargetExtensions = targetExtensions;
    }
    
    public static IndexingOptions FromEntity(IndexingOptionsEntity entity) =>
        new(
            entity.RootDirectory,
            entity.IncludeSubDirectories,
            entity.IndexInterval,
            entity.TargetExtensions.Split(',').ToHashSet()
        );
}