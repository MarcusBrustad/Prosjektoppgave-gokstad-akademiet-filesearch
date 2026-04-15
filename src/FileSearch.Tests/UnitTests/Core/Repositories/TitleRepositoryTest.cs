using FileSearch.Core.Database;
using FileSearch.Core.Models;
using FileSearch.Core.Repository;
using Microsoft.EntityFrameworkCore;

namespace FileSearch.Tests.UnitTests.Core.Repositories;

public class TitleRepositoryTest
{
    private readonly FilesearchDbContext _dbContext;
    private readonly TitleRepository _repo;
    private readonly HashedContentRepository _hashedContentRepository;

    public TitleRepositoryTest()
    {
        var options = new DbContextOptionsBuilder<FilesearchDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        _dbContext = new FilesearchDbContext(options);
        _repo = new TitleRepository(_dbContext);
        _hashedContentRepository = new HashedContentRepository(_dbContext);
    }


    [Fact]
    public async Task CreateAsync_EntityPersists()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        var title = Title.Create("tofile", content.Id);
        await _hashedContentRepository.CreateAsync(content);

        // Act
        var result = await _repo.CreateAsync(title);
        
        // Assert
        Assert.NotNull(result);
        Assert.Equal(title.Id, result.Id);
    }


    [Fact]
    public async Task GetTitlesLinkedToContentAsync_BothExist()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        var title = Title.Create("tofile", content.Id);
        await _hashedContentRepository.CreateAsync(content);
        await _repo.CreateAsync(title);

        // Act
        var result = await _repo.GetTitlesLinkedToContentAsync(content.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Single(result);
    }


    [Fact]
    public async Task GetTitlesLinkedToContentAsync_NoTitleExist()
    {
        // Arrange
        var content = HashedContent.Create("abc123", "path/tofile");
        await _hashedContentRepository.CreateAsync(content);

        // Act
        var result = await _repo.GetTitlesLinkedToContentAsync(content.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }
}