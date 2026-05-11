using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;

namespace FileSearch.Core.Services.Interfaces;

public interface IFileProcessingService
{
    Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(FileData file);
    Task<NotIndexedPath?> FileNotIndexedAsync(string filePath, NotIndexedPathType type, FailureReason reason);
}