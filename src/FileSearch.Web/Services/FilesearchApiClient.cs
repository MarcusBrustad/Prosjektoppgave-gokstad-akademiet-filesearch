using System.Net.Http.Json;
using FileSearch.Web.Common;
using FileSearch.Web.Models;

namespace FileSearch.Web.Services;

public class FilesearchApiClient(HttpClient client) : IFilesearchApiClient
{
    public async Task<Result<FilesearchResult>> GetFilesearch(string query, CancellationToken ct)
    {
        try
        {
            var url = $"/api/file?query={query}";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);

            using var res = await client.SendAsync(request, ct);

            if (!res.IsSuccessStatusCode)
            {
                var description = await res.Content.ReadAsStringAsync(ct);
                return Result<FilesearchResult>.Failure(description);
            }

            var result = await res.Content.ReadFromJsonAsync<FilesearchResult>(ct);
            return result is not null
                ? Result<FilesearchResult>.Success(result)
                : Result<FilesearchResult>.Failure("Empty response from API.");
        }
        catch (HttpRequestException ex)
        {
            return Result<FilesearchResult>.Failure($"Network problem: {ex.Message}");
        }
        catch (Exception ex)
        {
            return Result<FilesearchResult>.Failure($"Unkown error: {ex.Message}");
        }
    }

    public async Task<Result<bool>> PostIndexingOptions(IndexingRequest options, CancellationToken ct)
    {
        try
        {
            var url = $"/api/indexing";
            var res = await client.PostAsJsonAsync(url, options, ct);
            if (!res.IsSuccessStatusCode)
            {
                var description = await res.Content.ReadAsStringAsync(ct);
                return Result<bool>.Failure(description);
            }

            return Result<bool>.Success(true);
        }
        catch (Exception ex)
        {
            return Result<bool>.Failure($"Unknown error: {ex.Message}");
        }
    }
}