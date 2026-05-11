namespace Filesearch.Domain.Models;

public record FileData
{
    public string FilePath { get; init; }
    public DateTime LastWriteTime { get; init; }

    private FileData(string filePath, DateTime lastWriteTime)
    {
        FilePath = filePath;
        LastWriteTime = lastWriteTime;
    }
    
    public static FileData Create(string filePath, DateTime lwt) 
        => new(filePath, new DateTime(
            lwt.Year, lwt.Month, lwt.Day, 
            lwt.Hour, lwt.Minute, lwt.Second, lwt.Kind));

}