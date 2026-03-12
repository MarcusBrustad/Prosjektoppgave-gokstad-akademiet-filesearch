namespace FileSearch.Api.Errors;

public static class AppErrors
{
    public static Error FileNotFound { get; } = new(ErrorType.NotFound, "File not found");
    public static Error 
}