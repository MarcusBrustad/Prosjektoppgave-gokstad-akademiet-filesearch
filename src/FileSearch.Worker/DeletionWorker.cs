using System.Threading.Channels;
using FileSearch.Core.Configuration;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace FileSearch.Worker;

public class DeletionWorker(ILogger<DeletionWorker> logger,
    IServiceScopeFactory scopeFactory,
    IOptions<IndexingOptions> options) : BackgroundService
{
    private readonly IndexingOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var channel = Channel.CreateUnbounded<string>();
        
        using var scope = scopeFactory.CreateScope();
        var delFileService = scope.ServiceProvider.GetRequiredService<IDeleteFileService>(); 

        using var watcher = new FileSystemWatcher(_options.RootDirectory);
        watcher.IncludeSubdirectories = _options.IncludeSubDirectories;
        
        foreach (var extension in _options.TargetExtensions)
            watcher.Filters.Add(extension);

        watcher.Deleted += (sender, e) =>
        {
            if (logger.IsEnabled(LogLevel.Debug))
                logger.LogDebug("Queuing file for deletion {FilePath}", e.FullPath);
            channel.Writer.TryWrite(NormalizePath(e.FullPath));
        };

        watcher.EnableRaisingEvents = true;

        await foreach (var path in channel.Reader.ReadAllAsync(ct))
        {
            await delFileService.DeleteFileAsync(path);
        }
    }

    private string NormalizePath(string path)
    {
        if (_options.TargetExtensions.Any(path.EndsWith))
            return path;
        return Path.TrimEndingDirectorySeparator(path) + Path.DirectorySeparatorChar;
    }
}
