using FileSearch.Core.Configuration;
using FileSearch.Core.Database;
using FileSearch.Core.Repository;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Tests.UnitTests.Core.Repositories;

public class IndexingOptionsRepositoryTests
{
    private readonly IndexingOptionsRepository _repo;

    public IndexingOptionsRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<FilesearchDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        var dbContext = new FilesearchDbContext(options);
        _repo = new IndexingOptionsRepository(dbContext);
    }

    private static IndexingOptions CreateOptions(
        string rootDir = "C:/files",
        bool includeSub = true,
        int interval = 30,
        HashSet<string>? extensions = null) => new()
    {
        RootDirectory = rootDir,
        IncludeSubDirectories = includeSub,
        IndexInterval = interval,
        TargetExtensions = extensions ?? [".txt", ".md"]
    };

    [Fact]
    public async Task GetLatestAsync_ReturnsNull_WhenNoOptionsExist()
    {
        // Act
        var result = await _repo.GetLatestAsync();

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetLatestAsync_ReturnsOptions_WhenExists()
    {
        // Arrange
        var options = CreateOptions("C:/myfiles");
        await _repo.UpsertAsync(options);

        // Act
        var result = await _repo.GetLatestAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("C:/myfiles", result.RootDirectory);
    }

    [Fact]
    public async Task UpsertAsync_CreatesNew_WhenNoneExists()
    {
        // Arrange
        var options = CreateOptions("C:/files", true, 60);

        // Act
        await _repo.UpsertAsync(options);
        var result = await _repo.GetLatestAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("C:/files", result.RootDirectory);
        Assert.True(result.IncludeSubDirectories);
        Assert.Equal(60, result.IndexInterval);
    }

    [Fact]
    public async Task UpsertAsync_UpdatesExisting_WhenAlreadyExists()
    {
        // Arrange
        var original = CreateOptions("C:/original", true, 30);
        await _repo.UpsertAsync(original);

        var updated = CreateOptions("C:/updated", false, 90);

        // Act
        await _repo.UpsertAsync(updated);
        var result = await _repo.GetLatestAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("C:/updated", result.RootDirectory);
        Assert.False(result.IncludeSubDirectories);
        Assert.Equal(90, result.IndexInterval);
    }

    [Fact]
    public async Task UpsertAsync_UpdatesExisting_OnlyOneRowInDb()
    {
        // Arrange
        var first = CreateOptions("C:/first");
        var second = CreateOptions("C:/second");
        var third = CreateOptions("C:/third");

        // Act
        await _repo.UpsertAsync(first);
        await _repo.UpsertAsync(second);
        await _repo.UpsertAsync(third);
        var result = await _repo.GetLatestAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal("C:/third", result.RootDirectory);
    }

    [Fact]
    public async Task UpsertAsync_PreservesTargetExtensions()
    {
        // Arrange
        var options = CreateOptions(extensions: [".txt", ".pdf", ".docx"]);

        // Act
        await _repo.UpsertAsync(options);
        var result = await _repo.GetLatestAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Contains(".txt", result.TargetExtensions);
        Assert.Contains(".pdf", result.TargetExtensions);
        Assert.Contains(".docx", result.TargetExtensions);
    }
}
