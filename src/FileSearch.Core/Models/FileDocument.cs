using System.Text.Json.Serialization;

namespace FileSearch.Core.Models;

public class FileDocument
{
    
    public string Id { get; set; } 
    [JsonPropertyName("paths")] public List<string> FilePaths { get; set; } 
    [JsonPropertyName("innhold")] public string Content { get; set; }
    public DateOnly UploadedAt { get; set; } 
     

    private FileDocument(List<string> filePaths, string content, string hashedContentId)
    {
        Id = hashedContentId;
        Content = content;
        UploadedAt = DateOnly.FromDateTime(DateTime.UtcNow);
        FilePaths = filePaths;
    }

    public static FileDocument Create(List<string> filePaths, string content, string hashedContentId) 
        => new(filePaths, content, hashedContentId);
    
}