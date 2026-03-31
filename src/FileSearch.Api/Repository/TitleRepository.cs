using FileSearch.Api.DataBase;
using FileSearch.Api.Models;
using FileSearch.Api.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Api.Repository;

public class TitleRepository(FilesearchDbContext dbContext)
    : BaseRepository<Title>(dbContext), ITitleRepository
{
    public async Task<IEnumerable<Title>> GetTitlesLinkedToContentAsync(Guid contentHashId)
    {
        return await DbContext.Titles.Where(t => t.HashedContentId == contentHashId).ToListAsync();
    }
}