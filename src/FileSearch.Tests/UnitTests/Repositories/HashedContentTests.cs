using FileSearch.Api.Database;
using FileSearch.Api.Models;
using FileSearch.Api.Repository;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Tests;

public class HashedContentTests
{
    private readonly FilesearchDbContext _dbContext;
    private readonly HashedContentRepository _repository;

    public HashedContentTests()
    {
        var options = new DbContextOptionsBuilder<FilesearchDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _dbContext = new FilesearchDbContext(options);
        _repository = new HashedContentRepository(_dbContext);
    }

    
    
}