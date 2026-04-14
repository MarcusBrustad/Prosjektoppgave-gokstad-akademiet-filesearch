using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Tests.UnitTests.Core.Repositories;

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

    [Fact]
    public async Task CreateAsync_EntityPersists()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        
        // Act
        var result = await _repository.CreateAsync(content);
        var exists = await _repository.GetByIdAsync(content.Id);

        // Assert
        Assert.NotNull(result);
        Assert.NotNull(exists);
        Assert.Equal(exists.Id, result.Id);
    }


    [Fact]
    public async Task GetByIdAsync_EntityExists()
    {
        // Arrange
        var content =  HashedContent.Create("abc123", "path/tofile");
        var make = await _repository.CreateAsync(content);
        
        // Act
        var result = await _repository.GetByIdAsync(content.Id);

        // Assert
        Assert.NotNull(result);
    }

    
    [Fact]
    public async Task GetByIdAsync_EntityDoesNotExist()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        
        // Act
        var result = await _repository.GetByIdAsync(content.Id);

        // Assert
        Assert.Null(result);
    }
}