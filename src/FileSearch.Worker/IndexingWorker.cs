using FileSearch.Core.Configuration;
using FileSearch.Core.Models;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace FileSearch.Worker;

public class IndexingWorker(
    ILogger<IndexingWorker> logger,
    IServiceScopeFactory scopeFactory,
    IOptions<IndexingOptions> indexingOptions) : BackgroundService
{
    private readonly IndexingOptions _options = indexingOptions.Value;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            
            
            logger.LogInformation("IndexingWorker running at: {time}", DateTimeOffset.Now);
            
            using var scope = scopeFactory.CreateScope();
            var processingService = scope.ServiceProvider.GetRequiredService<IFileProcessingService>();
            await WalkAndProcessDirectory(processingService, stoppingToken);

            await Task.Delay(TimeSpan.FromMinutes(_options.IndexInterval), stoppingToken);
        }
    }


    private async Task WalkAndProcessDirectory(IFileProcessingService service, CancellationToken ct)
    {
        var root = _options.RootDirectory;
        var recursive = _options.IncludeSubDirectories;
        var targetExtensions = _options.TargetExtensions;
        
        int indexed = 0, unchanged = 0, failed = 0, skipped = 0;

        var stack = new Stack<string>();
        stack.Push(root);
        
        while (stack.Count > 0 && !ct.IsCancellationRequested)
        {
            var currentDir = stack.Pop();
            try
            {
                foreach (var file in Directory.EnumerateFiles(currentDir))
                {
                    var ext = Path.GetExtension(file);
                    if (!targetExtensions.Contains(ext))
                    {
                        await service.FileNotIndexedAsync(file, NotIndexedPathType.File,
                            FailureReason.UnsupportedExtension);
                        skipped++;
                        continue;
                    }

                   var result = await service.ProcessIncomingFileAsync(FileData.Create(file, File.GetLastWriteTimeUtc(file)));

                   if (result.IsSuccess)
                   {
                       if (result.Value?.Id == Guid.Empty)
                           unchanged++;
                       else
                           indexed++;
                   }
                   else
                   {
                       failed++;
                       logger.LogError("Failed: {File} - {Error}", Path.GetFileName(file), result.Error?.Description);
                   }
                    
                }

                if (!recursive) continue;
                foreach (var subDir in Directory.EnumerateDirectories(currentDir))
                    stack.Push(subDir);
            }
            catch (UnauthorizedAccessException ex)
            {
                logger.LogError(ex, "No Access to Directory");
                await service.FileNotIndexedAsync(currentDir, NotIndexedPathType.Directory,
                    FailureReason.UnauthorizedAccess);
            }

            await Task.Yield();
        }
        logger.LogInformation(
            "Indeksering ferdig — Indeksert: {Indexed} | Uendret: {Unchanged} | Feilet: {Failed} | Hoppet over: {Skipped}",
            indexed, unchanged, failed, skipped);
    }
}