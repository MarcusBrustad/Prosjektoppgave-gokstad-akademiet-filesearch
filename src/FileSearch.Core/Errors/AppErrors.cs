namespace FileSearch.Core.Errors;

public static class AppErrors
{
    public static Error FileNotFound { get; } = new(ErrorType.NotFound, "File not found");
    public static Error IndexFailed { get; } = new(ErrorType.BadRequest, "Could not add file to index");
    public static Error IndexNotFound { get; } = new(ErrorType.NotFound, "Index not found");
    public static Error SearchFailed { get; } = new(ErrorType.BadRequest, "Search failed");
    public static Error DuplicateFile { get; } = new(ErrorType.Conflict, "Duplicate file");

    public static Error InvalidSearchQuery { get; } = new(ErrorType.BadRequest, "Invalid search query");
    public static Error InvalidFile { get; } = new(ErrorType.BadRequest, "Invalid file");
    public static Error NoFile { get;  } = new (ErrorType.BadRequest, "No file uploaded");
    public static Error FileProcessingFailed { get; } = new(ErrorType.BadRequest, "File processing failed");
    public static Error RollbackFailed { get; } = new(ErrorType.InternalServerError, "Rollback failed");
    public static Error InvalidKey { get; } = new(ErrorType.BadRequest, "Invalid key");
    public static Error FileDeletionFailed { get; } = new(ErrorType.BadRequest, "Delete failed");
}