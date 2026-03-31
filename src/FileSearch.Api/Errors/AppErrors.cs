namespace FileSearch.Api.Errors;

public static class AppErrors
{
    public static Error FileNotFound { get; } = new(ErrorType.NotFound, "File not found");
    public static Error IndexFailed { get; } = new(ErrorType.BadRequest, "Could not add file to index");
    public static Error IndexNotFound { get; } = new(ErrorType.NotFound, "Index not found");
    public static Error SearchFailed { get; } = new(ErrorType.BadRequest, "Search failed");
    public static Error DuplicateFile { get; } = new(ErrorType.Conflict, "Duplicate file");
}