using FileSearch.Core.Errors;
using Microsoft.AspNetCore.Mvc;

namespace FileSearch.Api.Controllers;

public class ApiControllerBase : ControllerBase
{
    protected IActionResult HandleFailure(Result result)
    {
        if (result.Error == null)
            return StatusCode(500, "An unknown error has occurred.");
        
        var desc = result.Error.Description;
        
        return result.Error.Type switch
        {
            ErrorType.BadRequest => BadRequest(desc),
            ErrorType.Conflict => Conflict(desc),
            ErrorType.NotFound => NotFound(desc),
            ErrorType.Forbidden => StatusCode(403, desc),
            ErrorType.Unauthorized => Unauthorized(desc),
            _ => StatusCode(500, "Internal server error.")
        };
        
    }
}