using FileSearch.Api.Errors;
using FileSearch.Api.Models;

namespace FileSearch.Api.Repository.Interfaces;

public interface IFileRepository
{
    Task<Result<FileDocument>> IndexFileAsync(FileDocument document);
    Task<Result<FileDocument>> GetByIdAsync(Guid id);
    Task<Result<List<FileDocument>>> SearchAsync(string keyword);
}