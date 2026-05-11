using FileSearch.Core.Database;
using FileSearch.Core.Repository;
using Filesearch.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Tests.UnitTests.Core.Repositories;

public class NotIndexedPathRepositoryTests
{
    private readonly NotIndexedPathRepository _repo;

    public NotIndexedPathRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<FilesearchDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var dbContext = new FilesearchDbContext(options);
        _repo = new NotIndexedPathRepository(dbContext);
    }


    [Fact]
    public async Task CreateAsync_EntityPersists()
    {
        // Arrange
        var path = NotIndexedPath.Create("C:/files/test.txt", NotIndexedPathType.File, FailureReason.FileProcessingFailed);

        // Act
        var result = await _repo.CreateAsync(path);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(path.Id, result.Id);
    }


    [Fact]
    public async Task GetByPath_EntityExists()
    {
        // Arrange
        var path = NotIndexedPath.Create("C:/files/test.txt", NotIndexedPathType.File, FailureReason.FileProcessingFailed);
        await _repo.CreateAsync(path);

        // Act
        var result = await _repo.GetByPathAsync("C:/files/test.txt");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(path.Id, result.Id);
        Assert.Equal(path.FilePath, result.FilePath);
    }


    [Fact]
    public async Task GetByPath_EntityDoesNotExist()
    {
        // Arrange
        // (empty database)

        // Act
        var result = await _repo.GetByPathAsync("C:/files/nonexistent.txt");

        // Assert
        Assert.Null(result);
    }


    [Fact]
    public async Task GetByPaths_EntitiesExist()
    {
        // Arrange
        var path1 = NotIndexedPath.Create("C:/files/file1.txt", NotIndexedPathType.File, FailureReason.FileProcessingFailed);
        var path2 = NotIndexedPath.Create("C:/files/file2.txt", NotIndexedPathType.File, FailureReason.FileProcessingFailed);
        var path3 = NotIndexedPath.Create("C:/files/file3.txt", NotIndexedPathType.File, FailureReason.FileProcessingFailed);
        await _repo.CreateAsync(path1);
        await _repo.CreateAsync(path2);
        await _repo.CreateAsync(path3);

        // Act
        var result = await _repo.GetByPathsAsync(["C:/files/file1.txt", "C:/files/file3.txt"]);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.Contains(result, r => r.FilePath == "C:/files/file1.txt");
        Assert.Contains(result, r => r.FilePath == "C:/files/file3.txt");
    }


    [Fact]
    public async Task GetByPaths_NoEntitiesMatch()
    {
        // Arrange
        var path = NotIndexedPath.Create("C:/files/existing.txt", NotIndexedPathType.File, FailureReason.FileProcessingFailed);
        await _repo.CreateAsync(path);

        // Act
        var result = await _repo.GetByPathsAsync(["C:/files/other.txt"]);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }


    [Fact]
    public async Task GetAllByType_FileType_ReturnsOnlyFiles()
    {
        // Arrange
        var file1 = NotIndexedPath.Create("C:/files/file1.txt", NotIndexedPathType.File, FailureReason.FileProcessingFailed);
        var file2 = NotIndexedPath.Create("C:/files/file2.txt", NotIndexedPathType.File, FailureReason.IndexFailed);
        var dir = NotIndexedPath.Create("C:/files/subdir", NotIndexedPathType.Directory, FailureReason.UnauthorizedAccess);
        await _repo.CreateAsync(file1);
        await _repo.CreateAsync(file2);
        await _repo.CreateAsync(dir);

        // Act
        var result = await _repo.GetAllByTypeAsync(NotIndexedPathType.File);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.All(result, r => Assert.Equal(NotIndexedPathType.File, r.Type));
    }


    [Fact]
    public async Task GetAllByType_DirectoryType_ReturnsOnlyDirectories()
    {
        // Arrange
        var file = NotIndexedPath.Create("C:/files/file.txt", NotIndexedPathType.File, FailureReason.FileProcessingFailed);
        var dir1 = NotIndexedPath.Create("C:/files/dir1", NotIndexedPathType.Directory, FailureReason.UnauthorizedAccess);
        var dir2 = NotIndexedPath.Create("C:/files/dir2", NotIndexedPathType.Directory, FailureReason.UnauthorizedAccess);
        await _repo.CreateAsync(file);
        await _repo.CreateAsync(dir1);
        await _repo.CreateAsync(dir2);

        // Act
        var result = await _repo.GetAllByTypeAsync(NotIndexedPathType.Directory);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count);
        Assert.All(result, r => Assert.Equal(NotIndexedPathType.Directory, r.Type));
    }


    [Fact]
    public async Task GetAllByType_NoEntitiesOfType()
    {
        // Arrange
        var file = NotIndexedPath.Create("C:/files/file.txt", NotIndexedPathType.File, FailureReason.FileProcessingFailed);
        await _repo.CreateAsync(file);

        // Act
        var result = await _repo.GetAllByTypeAsync(NotIndexedPathType.Directory);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }
}
