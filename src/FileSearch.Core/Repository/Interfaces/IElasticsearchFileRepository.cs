using FileSearch.Core.Models;

namespace FileSearch.Core.Repository.Interfaces;

public interface IElasticsearchFileRepository
{
    Task<FileDocument> IndexFileAsync(FileDocument document);
    Task<FileDocument?> GetByIdAsync(string id);
    Task<List<FileSearchResult>> SearchAsync(string keyword);
    Task<List<FileDocument>> GetAllAsync();
    Task AddPathAsync(string id, string newPath);
    Task DeletePathAsync(string id, string path);
    Task DeleteFileAsync(string id);
    Task DeleteManyAsync(IEnumerable<string> ids);

}