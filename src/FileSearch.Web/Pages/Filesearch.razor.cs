using FileSearch.Web.Common;
using FileSearch.Web.Models;
using FileSearch.Web.Services;
using Microsoft.AspNetCore.Components;

namespace FileSearch.Web.Pages;

public partial class Filesearch : ComponentBase
{
    [Inject] private IFilesearchApiClient ApiClient { get; set; } = default!;

    private string _query = string.Empty;
    private Result<List<FilesearchResult>>? _result;
    private bool _loading;

    private async Task Search()
    {
        if (string.IsNullOrWhiteSpace(_query)) return;

        _loading = true;
        _result = null;
        _result = await ApiClient.GetFilesearch(_query);
        _loading = false;
    }
}