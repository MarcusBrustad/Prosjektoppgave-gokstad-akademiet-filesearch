using FileSearch.Api.DataBase;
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

    [Fact]
    public async Task CreateAsync_ReturnsCreatedEntity()
    {
        // Arrange
        var content = new HashedContent { Id = Guid.NewGuid(), ContentHash = "abc123", BucketPath = "path/toFile" };

        // Act
        var result = await _repository.CreateAsync(content);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(content.Id, result.Id);
    }

    [Fact]
    public async Task CreateAsync_EntityIsPersistedInDatabase()
    {
        // Arrange
        var content = new HashedContent { Id = Guid.NewGuid(), ContentHash = "abcd1234", BucketPath = "path/toFile" };
        
        // Act
        await _repository.CreateAsync(content);
        var inDb = await _dbContext.HashedContents.FindAsync(content.Id);

        // Assert
        Assert.NotNull(inDb);
    }

    [Fact]
    public async Task GetById_ReturnsEntity_WhenExists()
    {
        // Arrange
        var content = new HashedContent { Id = Guid.NewGuid(), ContentHash = "abcd1234", BucketPath = "path/toFile" };
        await _repository.CreateAsync(content);

        // Act
        var result = await _repository.GetByIdAsync(content.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(content.Id, result.Id);

    }
}