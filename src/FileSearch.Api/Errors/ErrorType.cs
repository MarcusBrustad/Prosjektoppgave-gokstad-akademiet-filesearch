namespace FileSearch.Api.Errors;

public enum ErrorType
{
    BadRequest,
    Conflict,
    NotFound,
    Forbidden,
    Validation,
    Unauthorized,
    SearchKeyWordWrong
}