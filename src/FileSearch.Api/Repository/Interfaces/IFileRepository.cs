using FileSearch.Api.Errors;
using FileSearch.Api.Models;

namespace FileSearch.Api.Repository.Interfaces;

public interface IFileRepository
{
    Task<FileDocument> IndexFileAsync(FileDocument document);
    Task<FileDocument?> GetByIdAsync(Guid id);
    Task<List<FileSearchResult>> SearchAsync(string keyword);
    Task AddTitleAsync(string contentHash, string newTitle);
}