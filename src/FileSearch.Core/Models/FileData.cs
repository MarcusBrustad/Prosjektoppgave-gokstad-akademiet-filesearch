namespace FileSearch.Core.Models;

public record FileData
{
    public string FilePath { get; init; }

    private FileData(string filePath)
    {
        FilePath = filePath;
    }
    
    public static FileData Create(string filePath) => new(filePath);
}