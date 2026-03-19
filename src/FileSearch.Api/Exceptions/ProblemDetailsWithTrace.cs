using Microsoft.AspNetCore.Mvc;

namespace FileSearch.Api.Exceptions;

public sealed class ProblemDetailsWithTrace : ProblemDetails
{
    public string? TraceId { get; init; }
    
    public Dictionary<string, string[]>? Errors { get; init; }
}