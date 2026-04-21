using Amazon.S3.Model;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;

namespace FileSearch.Worker;

public class Worker(ILogger<Worker> logger,
    IS3Repository s3Repo,
    IFileProcessingService processingService) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var newFiles = await s3Repo.ListFilesByPrefixAsync("placeholder");
            
            if (logger.IsEnabled(LogLevel.Information))
            {
                logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
            }

            await Task.Delay(1000, stoppingToken);
        }
    }

    private async Task ProcessFiles(IEnumerable<S3Object> files)
    {
        
        foreach (var file in files)
        {
            var newKey = "processing/"+file.Key;
            if (await s3Repo.TryHandleMoveFileAsync(file.Key, newKey))
            {
                logger.LogInformation("File moved to {newKey}", newKey);
                var result = processingService.ProcessIncomingFile()
            }
        }
    }

    private async Task<FileData> MakeFileData(S3Object file, string key)
    {
        
    }
}