using FileSearch.Api.Errors;
using Microsoft.AspNetCore.Mvc;

namespace FileSearch.Api.Controllers;

public class ApiControllerBase : ControllerBase
{
    protected IActionResult HandleFailure(Result result)
    {
        if (result.Error == null)
            return StatusCode(500, "An unkown error has occured.");

        return result.Error.Type switch
        {
            ErrorType.BadRequest => BadRequest(result.Error.Description),
            ErrorType.NotFound => NotFound(result.Error.Description),
            _ => StatusCode(500, "internal server Error.")
        };
    }
}