using FileSearch.Core.Configuration;
using FileSearch.Core.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FileSearch.Api.Controllers;

[ApiController]
[Route("/api/indexing")]
public class IndexingController(
    IIndexingService indexingService) : ApiControllerBase
{
    [HttpPost]
    public async Task<IActionResult> StartIndexingAsync([FromBody] IndexingOptions options)
    {
        var result = await indexingService.RunIndexingAsync(options, HttpContext.RequestAborted);
        return result.IsSuccess ? Ok() : HandleFailure(result);
    }
}