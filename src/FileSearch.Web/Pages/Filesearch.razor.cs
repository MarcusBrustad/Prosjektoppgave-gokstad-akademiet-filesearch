using FileSearch.Web.Common;
using FileSearch.Web.Models;
using FileSearch.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace FileSearch.Web.Pages;

public partial class Filesearch : ComponentBase
{
    [Inject] private IJSRuntime JsRuntime { get; set; } = default!;
        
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

    private string? _lastCopiedPath;

    private async Task CopyPath(string path)
    {
        if (string.IsNullOrEmpty(path)) return;

        await JsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", path);
        
        _lastCopiedPath = path;
        StateHasChanged(); // Viser "Kopiert!" umiddelbart

        await Task.Delay(2000);

        // Sjekk om vi skal fjerne feedback (hvis ikke brukeren har klikket på noe annet i mellomtiden)
        if (_lastCopiedPath == path)
        {
            _lastCopiedPath = null;
            StateHasChanged();
        }
    }

    private string GetbuttonClass(string path) =>
        _lastCopiedPath == path ? "btn-success" : "btn-outline-primary";
    private string GetIconClass(string path) => 
        _lastCopiedPath == path ? "bi bi-check-lg" : "bi bi-clipboard";

    private string GetButtonText(string path) => 
        _lastCopiedPath == path ? "Kopiert!" : "Kopier sti";
}