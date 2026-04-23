using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace FileSearch.Api.Controllers;

[ApiController]
[Route("/api/file")]
public class ElasticSearchController(
    IFileProcessingService processingService, 
    IFilesearchService searchService) 
    : ApiControllerBase
{

    // [HttpPost]
    // public async Task<IActionResult> UploadFileAsync([FromForm] IFormFile file)
    // {
    //     if (file.Length == 0)
    //         return HandleFailure(AppErrors.InvalidFile);
    //     FileData fileContent = FileData.Create(file.FileName, file.OpenReadStream(), file.ContentType);
    //     
    //     var result = await processingService.ProcessIncomingFileAsync(fileContent);
    //     return result.IsSuccess
    //         ? Ok(result.Value)
    //         : HandleFailure(result);
    // }

    [HttpGet]
    public async Task<IActionResult> SearchFilesAsync([FromQuery] string query)
    {
        if (string.IsNullOrEmpty(query))
            return HandleFailure(AppErrors.InvalidSearchQuery);
        
        var result = await searchService.SearchFilesAsync(query);
        return result.IsSuccess
            ? Ok(result.Value)
            : HandleFailure(result);
    }
}