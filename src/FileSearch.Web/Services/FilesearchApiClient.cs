using System.Net.Http.Json;
using FileSearch.Web.Models;

namespace FileSearch.Web.Services;

public class FilesearchApiClient(HttpClient client) : IFilesearchApiClient
{
    public async Task<FilesearchResult> GetFilesearch(string query, CancellationToken ct)
    {
        var url = $"/api/file?query={query}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);

        using var res = await client.SendAsync(request, ct);

        if (!res.IsSuccessStatusCode)
        {
            var description = await res.Content.ReadAsStringAsync(ct);
            return new FilesearchResult { IsSuccess = false, ErrorMessage = description };
        }

        var result = await res.Content.ReadFromJsonAsync<FilesearchResult>(ct);
        return result ?? new FilesearchResult { IsSuccess = false };
    }
}