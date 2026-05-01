using FileSearch.Core.Configuration;

namespace FileSearch.Core.Services.Interfaces;

public interface IDeletionService
{
    Task StartWatchingAsync(IndexingOptions options, CancellationToken ct);
}