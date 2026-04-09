namespace FileSearch.Core.Models;

public record FileData
{
    public string FileName { get; init; } 
    public Stream ContentStream { get; init; } 
    public string ContentType { get; init; } 

    private FileData(string fileName, Stream contentStream, string contentType)
    {
        FileName = fileName;
        ContentStream = contentStream;
        ContentType = contentType;
    }

    public static FileData Create(string fileName, Stream contentStream, string contentType)
        => new(fileName, contentStream, contentType);
}