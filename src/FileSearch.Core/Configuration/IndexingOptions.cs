namespace FileSearch.Core.Configuration;

public class IndexingOptions
{
    // TODO: Maybe do RootDirectories as an HashSet of rootDirectories to be indexed.
    
    public const string SectionName = "IndexingOptions";
    
    public string RootDirectory { get; set; } = string.Empty;
    public bool IncludeSubDirectories { get; set; } = true;
    
}