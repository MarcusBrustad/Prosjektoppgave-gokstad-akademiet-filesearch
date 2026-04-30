using FileSearch.Web.Common;
using FileSearch.Web.Models;

namespace FileSearch.Web.Services;

public interface IFilesearchApiClient
{
    Task<Result<FilesearchResult>> GetFilesearch(string query, CancellationToken ct = default);
    Task<Result<bool>> PostIndexingOptions(IndexingRequest options, CancellationToken ct = default);
}