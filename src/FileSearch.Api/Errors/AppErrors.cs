namespace FileSearch.Api.Errors;

public static class AppErrors
{
    public static Error FileNotFound { get; } = new(ErrorType.NotFound, "File not found");
    public static Error IndexFailed { get; } = new(ErrorType.Index, "Could not index properly");
    public static Error IndexNotFound { get; } = new(ErrorType.Index, "Index not found");
    public static Error FileNotIndexed { get; } = new(ErrorType.Index, "Could not add file to index");
    public static Error SearchFailed { get; } = new(ErrorType.Search, "Search failed");
    public static Error GetFailed { get; } = new(ErrorType.Index, "Could not retrieve file");
}