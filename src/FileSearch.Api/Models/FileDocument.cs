namespace FileSearch.Api.Models;

public class FileDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset UploadedAt { get; set; }
    public string S3Key { get; set; } = string.Empty;
}