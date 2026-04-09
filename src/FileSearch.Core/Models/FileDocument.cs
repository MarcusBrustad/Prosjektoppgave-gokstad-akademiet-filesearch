using System.Text.Json.Serialization;

namespace FileSearch.Core.Models;

public class FileDocument
{
    
    public Guid Id { get; set; } 
    public string FilePath { get; init; } = string.Empty;
    
    [JsonPropertyName("titles")] public List<string> Titles { get; set; } = [];
    [JsonPropertyName("innhold")] public string Content { get; set; } = string.Empty;
    [JsonPropertyName("content_hash")] public string ContentHash { get; set; } = string.Empty;
    public DateOnly UploadedAt { get; set; } 
    public string? S3Key { get; set; } = string.Empty;

    private FileDocument(List<string> titles,
        string filePath,
        string content,
        string contentHash,
        string? s3Key)
    {
        Id = Guid.NewGuid();
        FilePath = filePath;
        Content = content;
        ContentHash = contentHash;
        S3Key = s3Key;
        UploadedAt = DateOnly.FromDateTime(DateTime.UtcNow);
        Titles = titles;
    }

    public static FileDocument Create(List<string> titles,
        string filePath,
        string content,
        string contentHash,
        string? s3Key) 
            => new(titles, filePath, content, contentHash, s3Key);
        
    
}