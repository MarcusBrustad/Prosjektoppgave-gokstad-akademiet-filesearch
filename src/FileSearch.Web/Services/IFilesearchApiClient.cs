using FileSearch.Web.Models;

namespace FileSearch.Web.Services;

public interface IFilesearchApiClient
{
    Task<FilesearchResult> GetFilesearch(string query, CancellationToken ct = default);
}