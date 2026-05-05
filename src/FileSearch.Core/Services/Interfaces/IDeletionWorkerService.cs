using FileSearch.Core.Configuration;

namespace FileSearch.Core.Services.Interfaces;

public interface IDeletionWorkerService
{
    Task StartWatchingAsync(IndexingOptions options, CancellationToken ct);
}