using System.Text.Json.Serialization;

namespace FileSearch.Core.Models;

public class FileDocument
{
    
    public Guid Id { get; set; } 
    [JsonPropertyName("titles")] public List<string> FilePaths { get; set; } 
    [JsonPropertyName("innhold")] public string Content { get; set; }
    [JsonPropertyName("hashed_content_id")] public string HashedContentId { get; set; } 
    public DateOnly UploadedAt { get; set; } 
     

    private FileDocument(List<string> filePaths, string content, string hashedContentId)
    {
        Id = Guid.NewGuid();
        Content = content;
        HashedContentId = hashedContentId;
        UploadedAt = DateOnly.FromDateTime(DateTime.UtcNow);
        FilePaths = filePaths;
    }

    public static FileDocument Create(List<string> filePaths, string content, string hashedContentId) 
        => new(filePaths, content, hashedContentId);
    
}