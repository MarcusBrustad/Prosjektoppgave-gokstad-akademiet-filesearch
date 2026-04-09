namespace FileSearch.Core.Services;

public interface IFileProcessingService
{
    Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(IFormFile file);
}