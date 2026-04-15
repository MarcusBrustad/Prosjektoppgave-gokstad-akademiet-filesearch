using FileSearch.Core.Database;
using FileSearch.Core.Repository;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Tests.UnitTests.Core.Repositories;

public class TitleRepositoryTest
{
    private readonly FilesearchDbContext _dbContext;
    private readonly TitleRepository _repo;

    public TitleRepositoryTest()
    {
        var options = new DbContextOptionsBuilder<FilesearchDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _dbContext = new FilesearchDbContext(options);
        _repo = new TitleRepository(_dbContext);
    }
}