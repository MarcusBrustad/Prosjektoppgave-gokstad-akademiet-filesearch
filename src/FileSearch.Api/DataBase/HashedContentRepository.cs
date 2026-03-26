using FileSearch.Api.Models;

namespace FileSearch.Api.DataBase;

public class HashedContentRepository(FilesearchDbContext dbContext) : BaseRepository<HashedContent>(dbContext), IHashedContentRepository
{
    
}