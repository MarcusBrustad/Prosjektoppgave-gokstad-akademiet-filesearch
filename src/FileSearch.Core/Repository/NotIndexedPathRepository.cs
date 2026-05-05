using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Core.Repository;

public class NotIndexedPathRepository(FilesearchDbContext dbContext)
    : BaseRepository<NotIndexedPath>(dbContext), INotIndexedPathRepository
{
    public async Task<NotIndexedPath?> GetByPathAsync(string filePath)
    {
        return await DbContext.NotIndexedPaths.FirstOrDefaultAsync(p => p.FilePath == filePath);
    }

    public async Task<List<NotIndexedPath>> GetByPathsAsync(IEnumerable<string> filePaths)
    {
        return await DbContext.NotIndexedPaths.Where(p => filePaths.Contains(p.FilePath)).ToListAsync();
    }

    public async Task<List<NotIndexedPath>> GetAllByTypeAsync(NotIndexedPathType type)
    {
        return await DbContext.NotIndexedPaths.Where(p => p.Type == type).ToListAsync();
    }
}