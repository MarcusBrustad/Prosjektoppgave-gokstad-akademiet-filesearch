using System.Threading.Channels;
using FileSearch.Core.Configuration;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public partial class DeletionWorkerService(
    IDeleteFileService delFileService,
    ILogger<DeletionWorkerService> logger,
    IConfiguration configuration) : IDeletionWorkerService
{
    public async Task StartWatchingAsync(IndexingOptions options, CancellationToken ct)
    {
        var channel = Channel.CreateUnbounded<string>();
        var deletedCount = 0;

        var auditLogPath = configuration["DeletionAudit:LogPath"]
            ?? Path.Combine("logs", "deletion-audit.log");

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(auditLogPath))!);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not create audit log directory.");
        }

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

        try
        {
            await foreach (var path in channel.Reader.ReadAllAsync(ct))
            {
                var result = await delFileService.DeleteFileAsync(path);
                if (result.IsSuccess)
                {
                    deletedCount++;
                    LogDeletedFromIndexFilepath(logger, path);

                    try
                    {
                        await File.AppendAllTextAsync(auditLogPath,
                            $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss} | DELETED | {path}{Environment.NewLine}",
                            ct);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Failed to write to deletion audit log for {Path}", path);
                    }
                }
            }
        }
        finally
        {
            LogDeletionworkerStoppingDeletedCountFilesThisSession(logger, deletedCount);
        }
    }
    
    private static string NormalizePath(string path, IndexingOptions options)
    {
        if (options.TargetExtensions.Any(path.EndsWith))
            return path;
        
        return Path.TrimEndingDirectorySeparator(path) + Path.DirectorySeparatorChar;
    }
    
    [LoggerMessage(LogLevel.Information, "Deletion processed for: {filePath}")]
    static partial void LogDeletedFromIndexFilepath(ILogger<DeletionWorkerService> logger, string filePath);

    [LoggerMessage(LogLevel.Information, "DeletionWorker stopping. Deleted {count} files this session.")]
    static partial void LogDeletionworkerStoppingDeletedCountFilesThisSession(ILogger<DeletionWorkerService> logger, int count);
}