using FileSearch.Web.Common;
using FileSearch.Web.Models;
using FileSearch.Web.Services;
using Microsoft.AspNetCore.Components;

namespace FileSearch.Web.Pages;

public partial class Indexing : ComponentBase
{
    [Inject] private IFilesearchApiClient ApiClient { get; set; } = default!;
    private Result<bool>? _result;

    private string _rootDirectory = string.Empty;
    private bool _includeSubDirectories = true;
    private int _interval = 30;
    private bool _includeMd = true;
    private bool _includeTxt = true;
    private bool _includePdf = true;
    private bool _includeDocx = true;
    private bool _includeXlsx = true;
    private bool _includePptx = true;
    private bool _includeOdt = true;

    private async Task StartIndexing()
    {
        var allExtensions = new (string ext, bool includes)[]
        {
            (".md", includes: _includeMd),
            (".txt", includes: _includeTxt),
            (".pdf", includes: _includePdf),
            (".docx", includes: _includeDocx),
            (".xlsx", includes: _includeXlsx),
            (".pptx", includes: _includePptx),
            (".odt", includes: _includeOdt)
        };
        var targetExtensions = allExtensions.Where(x => x.includes).Select(x => x.ext).ToHashSet();

        var req = new IndexingRequest
        {
            RootDirectory = _rootDirectory,
            IncludeSubDirectories = _includeSubDirectories,
            IndexInterval = _interval,
            TargetExtensions = targetExtensions
        };

        _result = await ApiClient.PostIndexingOptions(req, CancellationToken.None);
    }
}