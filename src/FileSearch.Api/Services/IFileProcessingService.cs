using FileSearch.Api.DTOs;
using FileSearch.Api.Errors;

namespace FileSearch.Api.Services;

public interface IFileProcessingService
{
    Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(IFormFile file);
}