using FileSearch.Core.Database;
using FileSearch.Core.Repository;
using Filesearch.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Tests.UnitTests.Core.Repositories;

public class HashedContentRepositoryTests
{
    private readonly HashedContentRepository _repo;

    public HashedContentRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<FilesearchDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var dbContext = new FilesearchDbContext(options);
        _repo = new HashedContentRepository(dbContext);
    }

    [Fact]
    public async Task CreateAsync_EntityPersists()
    {
        // Arrange
        var content = HashedContent.Create("abc123");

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
        var content = HashedContent.Create("abc123");
        await _repo.CreateAsync(content);

        // Act
        var result = await _repo.GetByIdAsync(content.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(content.Id, result.Id);
    }

    [Fact]
    public async Task GetByIdAsync_EntityDoesNotExist()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var result = await _repo.GetByIdAsync(nonExistentId);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_EntitiesExist()
    {
        // Arrange
        var content1 = HashedContent.Create("abc123");
        await _repo.CreateAsync(content1);

        var content2 = HashedContent.Create("abc124");
        await _repo.CreateAsync(content2);

        // Act
        var result = await _repo.GetAllAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count());
    }

    [Fact]
    public async Task GetAllAsync_EntitiesDoNotExist()
    {
        // Arrange
        // (empty database)

        // Act
        var result = await _repo.GetAllAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task DeleteAsync_EntityDeleted()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _repo.CreateAsync(content);

        // Act
        await _repo.DeleteAsync(content);
        var exists = await _repo.GetByIdAsync(content.Id);

        // Assert
        Assert.Null(exists);
    }

    [Fact]
    public async Task GetHashedContentByHash_EntityExists()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _repo.CreateAsync(content);

        // Act
        var result = await _repo.GetHashedContentByHashAsync("abc123");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(content.Id, result.Id);
        Assert.Equal(content.ContentHash, result.ContentHash);
    }

    [Fact]
    public async Task GetHashedContentByHash_EntityDoesNotExist()
    {
        // Arrange
        // (empty database)

        // Act
        var result = await _repo.GetHashedContentByHashAsync("abc123");

        // Assert
        Assert.Null(result);
    }
}
