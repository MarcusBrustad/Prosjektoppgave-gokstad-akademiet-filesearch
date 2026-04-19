using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface IElasticsearchFileRepository
{
    Task<FileDocument> IndexFileAsync(FileDocument document);
    Task<FileDocument?> GetByIdAsync(Guid id);
    Task<List<FileSearchResult>> SearchAsync(string keyword);
    Task AddTitleAsync(string contentHash, string newTitle);
    Task DeleteTitleAsync(string contentId, string title);
    Task DeleteFileAsync(string hashedContentId);
}