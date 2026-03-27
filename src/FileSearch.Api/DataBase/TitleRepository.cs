using FileSearch.Api.Models;

namespace FileSearch.Api.DataBase;

public class TitleRepository(FilesearchDbContext dbContext): BaseRepository<Title>(dbContext), ITitleRepository
{
    
}