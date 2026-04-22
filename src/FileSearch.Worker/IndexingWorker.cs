using FileSearch.Core.Configuration;
using FileSearch.Core.Models;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace FileSearch.Worker;

public class IndexingWorker(ILogger<IndexingWorker> logger,
    IFileProcessingService processingService,
    IOptions<IndexingOptions> indexingOptions) : BackgroundService
{
    private readonly IndexingOptions _options = indexingOptions.Value;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("IndexingWorker running at: {time}", DateTimeOffset.Now);
            }
            await WalkAndProcessDirectory(stoppingToken);

            await Task.Delay(TimeSpan.FromMinutes(_options.IndexInterval), stoppingToken);
        }
    }


    private async Task WalkAndProcessDirectory(CancellationToken ct)
    {
        var root = _options.RootDirectory;
        var recursive = _options.IncludeSubDirectories;
        var targetExtensions = _options.TargetExtensions;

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
                        //TODO: FileProcessingService add path to NotIndexedPath db.
                        continue;
                    }

                    await processingService.ProcessIncomingFileAsync(FileData.Create(file));

                }

                if (!recursive)
                    continue;
                foreach (var subDir in Directory.EnumerateDirectories(currentDir))
                    stack.Push(subDir);
            }
            catch (UnauthorizedAccessException ex)
            {
                logger.LogError(ex, "No Access to Directory");
                //TODO: do method from service to add to NotIndexed db table with type Directory.
            }

            await Task.Yield();
        }
    }
}