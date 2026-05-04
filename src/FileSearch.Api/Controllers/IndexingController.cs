using FileSearch.Core.Configuration;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FileSearch.Api.Controllers;

[ApiController]
[Route("/api/indexing")]
public class IndexingController(
    IIndexingOptionsRepository indexingOptionsRepository) : ApiControllerBase
{
    [HttpPost]
    public async Task<IActionResult> StartIndexingAsync([FromBody] IndexingOptions options)
    {
        if (Uri.TryCreate(options.RootDirectory, UriKind.Absolute, out var uri) && uri.IsFile)
            options.RootDirectory = uri.LocalPath;

        await indexingOptionsRepository.UpsertAsync(options);
        return Ok();
    }
}