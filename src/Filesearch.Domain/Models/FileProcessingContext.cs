namespace Filesearch.Domain.Models;

public class FileProcessingContext
{
    public FileData FileData { get; set; }
    public string? FileContent { get; set; }
    public string? ContentHash { get; set; }
    public byte[]? FileContentBytes { get; set; }
    public bool IsBinary { get; set; }
    public HashedContent? HashedContent { get; set; }
    public IndexedPath? IndexedPath { get; set; }
    public FileDocument? Document { get; set; }
    public List<IndexedPath> LinkedPaths { get; set; } = [];
    public bool PathAddedToIndex { get; set; } = false;

    public FileProcessingContext(FileData fileData)
    {
        FileData = fileData;   
    }
}