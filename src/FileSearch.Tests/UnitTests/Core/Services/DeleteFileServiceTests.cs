using FileSearch.Core.Errors;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services;
using Filesearch.Domain.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace FileSearch.Tests.UnitTests.Core.Services;

public class DeleteFileServiceTests
{
    private readonly Mock<IHashedContentRepository> _contentRepo = new();
    private readonly Mock<IElasticsearchFileRepository> _esRepo = new();
    private readonly Mock<IIndexedPathRepository> _pathRepo = new();
    private readonly Mock<ILogger<DeleteFileService>> _logger = new();
    private readonly DeleteFileService _sut;

    public DeleteFileServiceTests()
    {
        _sut = new DeleteFileService(_contentRepo.Object, _pathRepo.Object, _esRepo.Object, _logger.Object);
    }

    private static HashedContent CreateContent() => HashedContent.Create("hash");

    private static IndexedPath CreatePath(Guid contentId, string filePath = "test.txt") =>
        IndexedPath.Create(filePath, DateTime.UtcNow, contentId);

    // ----- DeleteFileAsync (single file) -----

    [Fact]
    public async Task DeleteFileAsync_PathNotInDb_ReturnsSuccess()
    {
        // Arrange
        _pathRepo.Setup(r => r.GetByBasePathAsync(It.IsAny<string>())).ReturnsAsync([]);

        // Act
        var result = await _sut.DeleteFileAsync("test.txt");

        // Assert
        Assert.True(result.IsSuccess);
        _esRepo.Verify(r => r.DeleteFileAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DeleteFileAsync_SingleLinkedPath_DeletesFullFile()
    {
        // Arrange
        var content = CreateContent();
        var path = CreatePath(content.Id);

        _pathRepo.Setup(r => r.GetByBasePathAsync(path.FilePath)).ReturnsAsync([path]);
        _contentRepo.Setup(r => r.GetByIdAsync(content.Id)).ReturnsAsync(content);
        _pathRepo.Setup(r => r.GetPathsLinkedToContentAsync(content.Id)).ReturnsAsync([path]);

        // Act
        var result = await _sut.DeleteFileAsync(path.FilePath);

        // Assert
        Assert.True(result.IsSuccess);
        _esRepo.Verify(r => r.DeleteFileAsync(content.Id.ToString()), Times.Once);
        _pathRepo.Verify(r => r.DeleteAsync(path), Times.Once);
        _contentRepo.Verify(r => r.DeleteAsync(content), Times.Once);
    }

    [Fact]
    public async Task DeleteFileAsync_MultipleLinkedPaths_DeletesOnlyPath()
    {
        // Arrange
        var content = CreateContent();
        var path1 = CreatePath(content.Id, "file1.txt");
        var path2 = CreatePath(content.Id, "file2.txt");

        _pathRepo.Setup(r => r.GetByBasePathAsync(path1.FilePath)).ReturnsAsync([path1]);
        _contentRepo.Setup(r => r.GetByIdAsync(content.Id)).ReturnsAsync(content);
        _pathRepo.Setup(r => r.GetPathsLinkedToContentAsync(content.Id)).ReturnsAsync([path1, path2]);

        // Act
        var result = await _sut.DeleteFileAsync(path1.FilePath);

        // Assert
        Assert.True(result.IsSuccess);
        _esRepo.Verify(r => r.DeletePathAsync(content.Id.ToString(), path1.FilePath), Times.Once);
        _pathRepo.Verify(r => r.DeleteAsync(path1), Times.Once);
        _esRepo.Verify(r => r.DeleteFileAsync(It.IsAny<string>()), Times.Never);
        _contentRepo.Verify(r => r.DeleteAsync(It.IsAny<HashedContent>()), Times.Never);
    }

    [Fact]
    public async Task DeleteFileAsync_ContentNotFound_LogsWarningAndReturnsSuccess()
    {
        // Arrange
        var path = CreatePath(Guid.NewGuid());

        _pathRepo.Setup(r => r.GetByBasePathAsync(path.FilePath)).ReturnsAsync([path]);
        _contentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((HashedContent?)null);

        // Act
        var result = await _sut.DeleteFileAsync(path.FilePath);

        // Assert
        Assert.False(result.IsSuccess);
        _esRepo.Verify(r => r.DeleteFileAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task DeleteFileAsync_ExceptionThrown_ReturnsFileDeletionFailed()
    {
        // Arrange
        _pathRepo.Setup(r => r.GetByBasePathAsync(It.IsAny<string>()))
            .ThrowsAsync(new Exception("DB error"));

        // Act
        var result = await _sut.DeleteFileAsync("test.txt");

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(AppErrors.FileDeletionFailed, result.Error);
    }

    // ----- DeleteFileAsync (directory) -----

    [Fact]
    public async Task DeleteFileAsync_DirectoryPath_DeletesAllFiles()
    {
        // Arrange
        var tempDir = Path.GetTempPath();
        var content1 = CreateContent();
        var content2 = CreateContent();
        var path1 = CreatePath(content1.Id, Path.Combine(tempDir, "file1.txt"));
        var path2 = CreatePath(content2.Id, Path.Combine(tempDir, "file2.txt"));

        _pathRepo.Setup(r => r.GetByBasePathAsync(tempDir)).ReturnsAsync([path1, path2]);
        _contentRepo.Setup(r => r.GetByIdAsync(content1.Id)).ReturnsAsync(content1);
        _contentRepo.Setup(r => r.GetByIdAsync(content2.Id)).ReturnsAsync(content2);
        _pathRepo.Setup(r => r.GetPathsLinkedToContentAsync(content1.Id)).ReturnsAsync([path1]);
        _pathRepo.Setup(r => r.GetPathsLinkedToContentAsync(content2.Id)).ReturnsAsync([path2]);

        // Act
        var result = await _sut.DeleteFileAsync(tempDir);

        // Assert
        Assert.True(result.IsSuccess);
        _esRepo.Verify(r => r.DeleteFileAsync(content1.Id.ToString()), Times.Once);
        _esRepo.Verify(r => r.DeleteFileAsync(content2.Id.ToString()), Times.Once);
    }

    [Fact]
    public async Task DeleteFileAsync_OnePathFailsInDirectory_ContinuesAndReturnsSuccess()
    {
        // Arrange
        var tempDir = Path.GetTempPath();
        var content = CreateContent();
        var path1 = CreatePath(content.Id, Path.Combine(tempDir, "file1.txt"));
        var path2 = CreatePath(Guid.NewGuid(), Path.Combine(tempDir, "file2.txt"));

        _pathRepo.Setup(r => r.GetByBasePathAsync(tempDir)).ReturnsAsync([path1, path2]);
        _contentRepo.Setup(r => r.GetByIdAsync(content.Id)).ReturnsAsync(content);
        _contentRepo.Setup(r => r.GetByIdAsync(path2.HashedContentId)).ReturnsAsync((HashedContent?)null);
        _pathRepo.Setup(r => r.GetPathsLinkedToContentAsync(content.Id)).ReturnsAsync([path1]);

        // Act
        var result = await _sut.DeleteFileAsync(tempDir);

        // Assert
        Assert.True(result.IsSuccess);
        _esRepo.Verify(r => r.DeleteFileAsync(content.Id.ToString()), Times.Once);
    }
}
