using FileSearch.Api.DataBase;
using FileSearch.Api.Models;
using FileSearch.Api.Repository.Interfaces;

namespace FileSearch.Api.Repository;

public class TitleRepository(FilesearchDbContext dbContext): BaseRepository<Title>(dbContext), ITitleRepository
{
    
}