using FileSearch.Core.Configuration;
using FileSearch.Core.Errors;

namespace FileSearch.Core.Services.Interfaces;

public interface IIndexingService
{
    Task<Result> RunIndexingAsync(IndexingOptions options, CancellationToken ct = default);
}