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
    public async Task<IActionResult> SetIndexingOptionsAsync([FromBody] IndexingOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.RootDirectory))
            return BadRequest("RootDirectory cannot be empty.");

        if (options.IndexInterval <= 0)
            return BadRequest("IndexInterval must be greater than 0.");

        if (options.TargetExtensions.Count == 0)
            return BadRequest("TargetExtensions cannot be empty.");

        if (Uri.TryCreate(options.RootDirectory, UriKind.Absolute, out var uri) && uri.IsFile)
            options.RootDirectory = uri.LocalPath;

        await indexingOptionsRepository.UpsertAsync(options);
        return Ok();
    }
}