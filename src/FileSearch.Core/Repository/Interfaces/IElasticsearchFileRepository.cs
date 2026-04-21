using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface IElasticsearchFileRepository
{
    Task<FileDocument> IndexFileAsync(FileDocument document);
    Task<FileDocument?> GetByIdAsync(Guid id);
    Task<List<FileSearchResult>> SearchAsync(string keyword);
    Task AddPathAsync(string contentHash, string newPath);
    Task DeletePathAsync(string contentId, string path);
    Task DeleteFileAsync(string hashedContentId);
}