using FileSearch.Api.Models;

namespace FileSearch.Api.Repository;

public interface IFileRepository
{
    Task<FileDocument> IndexFileAsync(FileDocument entity);
    Task<FileDocument> GetByIdAsync(Guid id);
    Task<IEnumerable<FileDocument>> SearchAsync(string keyword);
}