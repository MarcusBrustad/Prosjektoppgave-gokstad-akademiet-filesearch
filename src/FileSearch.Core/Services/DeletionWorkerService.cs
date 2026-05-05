using System.Threading.Channels;
using FileSearch.Core.Configuration;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class DeletionWorkerService(IDeleteFileService delFileService,ILogger<DeletionWorkerService> logger) : IDeletionWorkerService
{
    public async Task StartWatchingAsync(IndexingOptions options, CancellationToken ct)
    {
        var channel = Channel.CreateUnbounded<string>();

        using var watcher = new FileSystemWatcher(options.RootDirectory);
        watcher.IncludeSubdirectories = options.IncludeSubDirectories;
        foreach (var extension in options.TargetExtensions)
            watcher.Filters.Add($"*{extension}");

        watcher.Deleted += (sender, e) =>
        {
            if (logger.IsEnabled(LogLevel.Debug))
                logger.LogDebug("Queuing file for deletion {FilePath}", e.FullPath);
            channel.Writer.TryWrite(NormalizePath(e.FullPath, options));
        };

        watcher.EnableRaisingEvents = true;

        await foreach (var path in channel.Reader.ReadAllAsync(ct))
        {
            await delFileService.DeleteFileAsync(path);
        }    
    }
    
    private string NormalizePath(string path, IndexingOptions options)
    {
        if (options.TargetExtensions.Any(path.EndsWith))
            return path;
        return Path.TrimEndingDirectorySeparator(path) + Path.DirectorySeparatorChar;
    }
}