using FileSearch.Core.Database;
using FileSearch.Core.Repository;
using Filesearch.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Tests.UnitTests.Core.Repositories;

public class IndexedPathRepositoryTests
{
    private readonly IndexedPathRepository _repo;
    private readonly HashedContentRepository _hashedContentRepository;

    public IndexedPathRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<FilesearchDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var dbContext = new FilesearchDbContext(options);
        _repo = new IndexedPathRepository(dbContext);
        _hashedContentRepository = new HashedContentRepository(dbContext);
    }

    [Fact]
    public async Task CreateAsync_EntityPersists()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);
        var path = IndexedPath.Create("C:/files/test.txt", DateTime.UtcNow, content.Id);

        // Act
        var result = await _repo.CreateAsync(path);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(path.Id, result.Id);
    }

    [Fact]
    public async Task GetByIdAsync_EntityExists()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);
        var path = IndexedPath.Create("C:/files/test.txt", DateTime.UtcNow, content.Id);
        await _repo.CreateAsync(path);

        // Act
        var result = await _repo.GetByIdAsync(path.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(path.Id, result.Id);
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
    public async Task DeleteAsync_EntityDeleted()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);
        var path = IndexedPath.Create("C:/files/test.txt", DateTime.UtcNow, content.Id);
        await _repo.CreateAsync(path);

        // Act
        await _repo.DeleteAsync(path);
        var exists = await _repo.GetByIdAsync(path.Id);

        // Assert
        Assert.Null(exists);
    }

    [Fact]
    public async Task DeleteMultipleAsync_EntitiesDeleted()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);
        var path1 = IndexedPath.Create("C:/files/file1.txt", DateTime.UtcNow, content.Id);
        var path2 = IndexedPath.Create("C:/files/file2.txt", DateTime.UtcNow, content.Id);
        await _repo.CreateAsync(path1);
        await _repo.CreateAsync(path2);

        // Act
        await _repo.DeleteMultipleAsync([path1, path2]);
        var remaining = await _repo.GetAllAsync();

        // Assert
        Assert.Empty(remaining);
    }

    [Fact]
    public async Task GetPathsLinkedToContentAsync_BothExist()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);
        var path = IndexedPath.Create("C:/files/test.txt", DateTime.UtcNow, content.Id);
        await _repo.CreateAsync(path);

        // Act
        var result = await _repo.GetPathsLinkedToContentAsync(content.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result);
    }

    [Fact]
    public async Task GetPathsLinkedToContentAsync_NoPathsExist()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);

        // Act
        var result = await _repo.GetPathsLinkedToContentAsync(content.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetByPathAsync_EntityExists()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);
        var path = IndexedPath.Create("C:/files/test.txt", DateTime.UtcNow, content.Id);
        await _repo.CreateAsync(path);

        // Act
        var result = await _repo.GetByPathAsync("C:/files/test.txt");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(path.Id, result.Id);
        Assert.Equal(path.FilePath, result.FilePath);
    }

    [Fact]
    public async Task GetByPathAsync_EntityDoesNotExist()
    {
        // Arrange
        // (empty database)

        // Act
        var result = await _repo.GetByPathAsync("C:/files/nonexistent.txt");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetByBasePathAsync_EntitiesExist()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);
        var path1 = IndexedPath.Create("C:/files/sub/file1.txt", DateTime.UtcNow, content.Id);
        var path2 = IndexedPath.Create("C:/files/sub/file2.txt", DateTime.UtcNow, content.Id);
        var path3 = IndexedPath.Create("C:/other/file3.txt", DateTime.UtcNow, content.Id);
        await _repo.CreateAsync(path1);
        await _repo.CreateAsync(path2);
        await _repo.CreateAsync(path3);

        // Act
        var result = await _repo.GetByBasePathAsync("C:/files/sub");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetByBasePathAsync_NoEntitiesMatchBasePath()
    {
        // Arrange
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);
        var path = IndexedPath.Create("C:/other/file.txt", DateTime.UtcNow, content.Id);
        await _repo.CreateAsync(path);

        // Act
        var result = await _repo.GetByBasePathAsync("C:/files");

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }


    [Fact]
    public async Task UpdateAsync_LastWriteTimeIsUpdated()
    {
        // Arrange
        var originalTime = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var content = HashedContent.Create("abc123");
        await _hashedContentRepository.CreateAsync(content);
        var path = IndexedPath.Create("C:/files/test.txt", originalTime, content.Id);
        await _repo.CreateAsync(path);

        var updatedTime = new DateTime(2025, 6, 15, 12, 0, 0, DateTimeKind.Utc);
        var updatedPath = path with { LastWriteTime = updatedTime };

        // Act
        await _repo.UpdateAsync(updatedPath);
        var result = await _repo.GetByIdAsync(path.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(updatedTime, result.LastWriteTime);
        Assert.NotEqual(originalTime, result.LastWriteTime);
    }
}
