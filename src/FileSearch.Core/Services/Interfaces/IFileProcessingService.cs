using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;
using FileSearch.Core.Models;

namespace FileSearch.Core.Services;

public interface IFileProcessingService
{
    Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(FileData file);
}