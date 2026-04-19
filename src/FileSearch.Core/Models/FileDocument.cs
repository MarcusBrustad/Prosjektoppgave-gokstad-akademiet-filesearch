using System.Text.Json.Serialization;

namespace FileSearch.Core.Models;

public class FileDocument
{
    
    public Guid Id { get; set; } 
    [JsonPropertyName("titles")] public List<string> Titles { get; set; } 
    [JsonPropertyName("innhold")] public string Content { get; set; }
    [JsonPropertyName("hashed_content_id")] public string HashedContentId { get; set; } 
    public DateOnly UploadedAt { get; set; } 
    public string? S3Key { get; set; } 

    private FileDocument(List<string> titles,
        string content,
        string hashedContentId,
        string? s3Key)
    {
        Id = Guid.NewGuid();
        Content = content;
        HashedContentId = hashedContentId;
        S3Key = s3Key;
        UploadedAt = DateOnly.FromDateTime(DateTime.UtcNow);
        Titles = titles;
    }

    public static FileDocument Create(List<string> titles,
        string content,
        string hashedContentId,
        string? s3Key) 
            => new(titles, content, hashedContentId, s3Key);
        
    
}