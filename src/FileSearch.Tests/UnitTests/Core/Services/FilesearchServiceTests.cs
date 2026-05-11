using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services;
using Filesearch.Domain.Models;
using Moq;

namespace FileSearch.Tests.UnitTests.Core.Services;

public class FilesearchServiceTests
{
    private readonly Mock<IElasticsearchFileRepository> _esRepo = new();
    private readonly FilesearchService _sut;

    public FilesearchServiceTests()
    {
        _sut = new FilesearchService(_esRepo.Object);
    }

    private static FileSearchResult CreateSearchResult(List<string> paths, List<string> highlights)
    {
        var document = FileDocument.Create(paths, "some content", Guid.NewGuid().ToString());
        var highlightEntry = HighlightEntry.Create("innhold", highlights);
        return FileSearchResult.Create(document, [highlightEntry], 1.0);
    }


    [Fact]
    public async Task SearchFilesAsync_ResultsReturned_MapsToDto()
    {
        // Arrange
        var searchResults = new List<FileSearchResult>
        {
            CreateSearchResult(["C:/files/doc1.txt"], ["matched <em>keyword</em> here"]),
            CreateSearchResult(["C:/files/doc2.txt", "C:/backup/doc2.txt"], ["another <em>keyword</em>"])
        };
        _esRepo.Setup(r => r.SearchAsync(It.IsAny<string>())).ReturnsAsync(searchResults);

        // Act
        var result = await _sut.SearchFilesAsync("keyword");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal(2, result.Value.Count());
    }


    [Fact]
    public async Task SearchFilesAsync_ResultsReturned_PathsMappedCorrectly()
    {
        // Arrange
        var paths = new List<string> { "C:/files/doc1.txt", "C:/backup/doc1.txt" };
        var searchResults = new List<FileSearchResult> { CreateSearchResult(paths, ["a <em>match</em>"]) };
        _esRepo.Setup(r => r.SearchAsync(It.IsAny<string>())).ReturnsAsync(searchResults);

        // Act
        var result = await _sut.SearchFilesAsync("match");

        // Assert
        var dto = result.Value!.Single();
        Assert.Equal(2, dto.Paths.Count);
        Assert.Contains("C:/files/doc1.txt", dto.Paths);
        Assert.Contains("C:/backup/doc1.txt", dto.Paths);
    }


    [Fact]
    public async Task SearchFilesAsync_ResultsReturned_HighlightsMappedCorrectly()
    {
        // Arrange
        var highlights = new List<string> { "first <em>hit</em>", "second <em>hit</em>" };
        var searchResults = new List<FileSearchResult> { CreateSearchResult(["C:/files/doc.txt"], highlights) };
        _esRepo.Setup(r => r.SearchAsync(It.IsAny<string>())).ReturnsAsync(searchResults);

        // Act
        var result = await _sut.SearchFilesAsync("hit");

        // Assert
        var dto = result.Value!.Single();
        Assert.Equal(2, dto.Highlights.Count);
        Assert.Contains("first <em>hit</em>", dto.Highlights);
        Assert.Contains("second <em>hit</em>", dto.Highlights);
    }


    [Fact]
    public async Task SearchFilesAsync_NoResults_ReturnsEmptyList()
    {
        // Arrange
        _esRepo.Setup(r => r.SearchAsync(It.IsAny<string>())).ReturnsAsync([]);

        // Act
        var result = await _sut.SearchFilesAsync("nothing");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Empty(result.Value);
    }


    [Fact]
    public async Task SearchFilesAsync_PassesSearchStringToRepository()
    {
        // Arrange
        _esRepo.Setup(r => r.SearchAsync(It.IsAny<string>())).ReturnsAsync([]);

        // Act
        await _sut.SearchFilesAsync("my query");

        // Assert
        _esRepo.Verify(r => r.SearchAsync("my query"), Times.Once);
    }
}
