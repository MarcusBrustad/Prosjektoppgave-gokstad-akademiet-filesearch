using System.Threading.Channels;
using FileSearch.Core.Configuration;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;

namespace FileSearch.Worker;

public class DeletionWorker(ILogger<DeletionWorker> logger,
    IServiceScopeFactory scopeFactory) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var channel = Channel.CreateUnbounded<string>();
        
        using var scope = scopeFactory.CreateScope();
        var delFileService = scope.ServiceProvider.GetRequiredService<IDeleteFileService>(); 
        var optionsRepo = scope.ServiceProvider.GetRequiredService<IIndexingOptionsRepository>();
        var options = await optionsRepo.GetLatestAsync();

        if (options is null)
        {
            logger.LogInformation("No indexing options found, DeletionWorker will not start");
            return;
        }

        using var watcher = new FileSystemWatcher(options.RootDirectory);
        watcher.IncludeSubdirectories = options.IncludeSubDirectories;
        
        foreach (var extension in options.TargetExtensions)
            watcher.Filters.Add(extension);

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
