using System.Text.Json.Serialization;

namespace Filesearch.Domain.Models;

public class FileDocument
{
    [JsonIgnore]
    public string Id { get; set; } 
    
    [JsonPropertyName("paths")] 
    public List<string> FilePaths { get; set; } 
    
    [JsonPropertyName("content"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Content { get; set; }
    
    [JsonPropertyName("data"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Data { get; set; }
    
    [JsonPropertyName("uploaded_at")]
    public DateOnly UploadedAt { get; set; }
    
    [JsonConstructor]
    private FileDocument() { }

    private FileDocument(List<string> filePaths, string? content,string? data, string hashedContentId)
    {
        Id = hashedContentId;
        Content = content;
        Data = data;
        UploadedAt = DateOnly.FromDateTime(DateTime.UtcNow);
        FilePaths = filePaths;
    }

    public static FileDocument Create(List<string> filePaths, string content, string hashedContentId) 
        => new(filePaths, content, null, hashedContentId);
    
    public static FileDocument CreateBinary(List<string> filePaths, string base64Data, string hashedContentId)
        => new(filePaths, null, base64Data, hashedContentId);
    
}