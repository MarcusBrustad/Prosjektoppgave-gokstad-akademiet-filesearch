using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Tests.UnitTests.Core.Repositories;

public class HashedContentRepositoryTests
{
    private readonly FilesearchDbContext _dbContext;
    private readonly HashedContentRepository _repo;

    public HashedContentRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<FilesearchDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _dbContext = new FilesearchDbContext(options);
        _repo = new HashedContentRepository(_dbContext);
    }

    [Fact]
    public async Task CreateAsync_EntityPersists()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        
        // Act
        var result = await _repo.CreateAsync(content);
        var exists = await _repo.GetByIdAsync(content.Id);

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
        var make = await _repo.CreateAsync(content);
        
        // Act
        var result = await _repo.GetByIdAsync(content.Id);

        // Assert
        Assert.NotNull(result);
    }

    
    [Fact]
    public async Task GetByIdAsync_EntityDoesNotExist()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        
        // Act
        var result = await _repo.GetByIdAsync(content.Id);

        // Assert
        Assert.Null(result);
    }


    [Fact]
    public async Task GetAllAsync_EntitiesExists()
    {
        // Arrange
        var content1 = HashedContent.Create("abc123", "path/tofile");
        await _repo.CreateAsync(content1);
        
        var content2 = HashedContent.Create("abc124", "path/tofile2");
        await _repo.CreateAsync(content2);
        
        // Act
        var result = await _repo.GetAllAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
    }


    [Fact]
    public async Task GetAllAsync_EntitiesDoesNotExist()
    {
        // Act
        var result = await _repo.GetAllAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }


    [Fact]
    public async Task UpdateAsync_EntityExists()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        await _repo.CreateAsync(content);
        
        // Act
        var updated = content.UpdateBucketPath("path/tonewfile");
        var result = await _repo.UpdateAsync(updated);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(updated, result);
        Assert.Equal("path/tonewfile", result.BucketPath);
    }


    [Fact]
    public async Task DeleteAsync_EntityDeleted()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        await _repo.CreateAsync(content);

        // Act
        var result = await _repo.DeleteAsync(content);
        var exists = await _repo.GetByIdAsync(content.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Null(exists);
        Assert.Equal(content, result);
    }


    [Fact]
    public async Task GetHashedContentByHash_EntityExists()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        await _repo.CreateAsync(content);

        // Act
        var result = await _repo.GetHashedContentByHash("abc123");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(content, result);
    }


    [Fact]
    public async Task GetHashedContentByHash_EntityDoesNotExists()
    {
        
        // Act
        var result = await _repo.GetHashedContentByHash("abc123");

        // Assert
        Assert.Null(result);
    }

}