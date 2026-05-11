using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services;
using Filesearch.Domain.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace FileSearch.Tests.UnitTests.Core.Services;

public class FileProcessingServiceTests : IDisposable
{
    private readonly Mock<IHashedContentRepository> _contentRepo = new();
    private readonly Mock<IElasticsearchFileRepository> _esRepo = new();
    private readonly Mock<IIndexedPathRepository> _pathRepo = new();
    private readonly Mock<INotIndexedPathRepository> _notIndexedRepo = new();
    private readonly Mock<ILogger<FileProcessingService>> _logger = new();
    private readonly FileProcessingService _sut;

    private readonly string _tempDir;
    private readonly string _tempFilePath;
    private const string FileContent = "test file content";

    public FileProcessingServiceTests()
    {
        _sut = new FileProcessingService(
            _contentRepo.Object,
            _esRepo.Object,
            _pathRepo.Object,
            _notIndexedRepo.Object,
            _logger.Object);

        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);
        _tempFilePath = Path.Combine(_tempDir, "testfile.txt");
        File.WriteAllText(_tempFilePath, FileContent);

        _notIndexedRepo.Setup(r => r.GetByPathAsync(It.IsAny<string>())).ReturnsAsync((NotIndexedPath?)null);
        _notIndexedRepo.Setup(r => r.CreateAsync(It.IsAny<NotIndexedPath>()))
            .ReturnsAsync((NotIndexedPath n) => n);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private FileData CreateFileData(string? filePath = null) =>
        FileData.Create(filePath ?? _tempFilePath, File.GetLastWriteTimeUtc(filePath ?? _tempFilePath));

    private HashedContent CreateHashedContent() => HashedContent.Create("somehash");

    private IndexedPath CreateIndexedPath(Guid contentId, string? filePath = null) =>
        IndexedPath.Create(filePath ?? _tempFilePath, DateTime.UtcNow, contentId);

    // ----- File not found -----

    [Fact]
    public async Task ProcessIncomingFileAsync_FileNotFound_ReturnsFileProcessingFailed()
    {
        // Arrange
        var missing = FileData.Create(Path.Combine(_tempDir, "nonexistent.txt"), DateTime.UtcNow);
        _pathRepo.Setup(r => r.GetByPathAsync(It.IsAny<string>())).ReturnsAsync((IndexedPath?)null);

        // Act
        var result = await _sut.ProcessIncomingFileAsync(missing);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(AppErrors.FileProcessingFailed, result.Error);
    }

    // ----- File unchanged -----

    [Fact]
    public async Task ProcessIncomingFileAsync_FileUnchanged_ReturnsUnchangedDto()
    {
        // Arrange
        var lastWriteTime = new DateTime(2025, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var fileData = FileData.Create(_tempFilePath, lastWriteTime);
        var content = CreateHashedContent();
        var existingPath = IndexedPath.Create(_tempFilePath, lastWriteTime, content.Id);

        _pathRepo.Setup(r => r.GetByPathAsync(_tempFilePath)).ReturnsAsync(existingPath);

        // Act
        var result = await _sut.ProcessIncomingFileAsync(fileData);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(Guid.Empty, result.Value!.Id);
    }

    // ----- Full file (new content) -----

    [Fact]
    public async Task ProcessIncomingFileAsync_NewFile_NewContent_ReturnsSuccess()
    {
        // Arrange
        var fileData = CreateFileData();
        var content = CreateHashedContent();
        var indexedPath = CreateIndexedPath(content.Id);
        var document = FileDocument.Create([_tempFilePath], FileContent, content.Id.ToString());

        _pathRepo.Setup(r => r.GetByPathAsync(_tempFilePath)).ReturnsAsync((IndexedPath?)null);
        _contentRepo.Setup(r => r.GetHashedContentByHashAsync(It.IsAny<string>())).ReturnsAsync((HashedContent?)null);
        _contentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>())).ReturnsAsync(content);
        _pathRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>())).ReturnsAsync(indexedPath);
        _esRepo.Setup(r => r.IndexFileAsync(It.IsAny<FileDocument>())).ReturnsAsync(document);

        // Act
        var result = await _sut.ProcessIncomingFileAsync(fileData);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(indexedPath.Id, result.Value!.Id);
        _contentRepo.Verify(r => r.CreateAsync(It.IsAny<HashedContent>()), Times.Once);
        _pathRepo.Verify(r => r.CreateAsync(It.IsAny<IndexedPath>()), Times.Once);
        _esRepo.Verify(r => r.IndexFileAsync(It.IsAny<FileDocument>()), Times.Once);
    }

    [Fact]
    public async Task ProcessIncomingFileAsync_NewFile_IndexFails_RollsBackAndReturnsIndexFailed()
    {
        // Arrange
        var fileData = CreateFileData();
        var content = CreateHashedContent();
        var indexedPath = CreateIndexedPath(content.Id);

        _pathRepo.Setup(r => r.GetByPathAsync(_tempFilePath)).ReturnsAsync((IndexedPath?)null);
        _contentRepo.Setup(r => r.GetHashedContentByHashAsync(It.IsAny<string>())).ReturnsAsync((HashedContent?)null);
        _contentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>())).ReturnsAsync(content);
        _pathRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>())).ReturnsAsync(indexedPath);
        _esRepo.Setup(r => r.IndexFileAsync(It.IsAny<FileDocument>())).ThrowsAsync(new Exception("ES down"));
        _pathRepo.Setup(r => r.DeleteAsync(It.IsAny<IndexedPath>())).Returns(Task.CompletedTask);
        _contentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>())).Returns(Task.CompletedTask);

        // Act
        var result = await _sut.ProcessIncomingFileAsync(fileData);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(AppErrors.IndexFailed, result.Error);
        _pathRepo.Verify(r => r.DeleteAsync(indexedPath), Times.Once);
        _contentRepo.Verify(r => r.DeleteAsync(content), Times.Once);
    }

    [Fact]
    public async Task ProcessIncomingFileAsync_NewFile_DbFailureOnContentCreate_ReturnsFileProcessingFailed()
    {
        // Arrange
        var fileData = CreateFileData();

        _pathRepo.Setup(r => r.GetByPathAsync(_tempFilePath)).ReturnsAsync((IndexedPath?)null);
        _contentRepo.Setup(r => r.GetHashedContentByHashAsync(It.IsAny<string>())).ReturnsAsync((HashedContent?)null);
        _contentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>())).ThrowsAsync(new Exception("DB error"));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(fileData);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(AppErrors.FileProcessingFailed, result.Error);
    }

    // ----- Only path (existing content) -----

    [Fact]
    public async Task ProcessIncomingFileAsync_NewFile_ExistingContent_ReturnsSuccess()
    {
        // Arrange
        var fileData = CreateFileData();
        var content = CreateHashedContent();
        var indexedPath = CreateIndexedPath(content.Id);
        var otherPath = CreateIndexedPath(content.Id, "C:/other/file.txt");

        _pathRepo.Setup(r => r.GetByPathAsync(_tempFilePath)).ReturnsAsync((IndexedPath?)null);
        _contentRepo.Setup(r => r.GetHashedContentByHashAsync(It.IsAny<string>())).ReturnsAsync(content);
        _pathRepo.Setup(r => r.GetPathsLinkedToContentAsync(content.Id)).ReturnsAsync([otherPath]);
        _pathRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>())).ReturnsAsync(indexedPath);
        _esRepo.Setup(r => r.AddPathAsync(It.IsAny<string>(), It.IsAny<string>())).Returns(Task.CompletedTask);

        // Act
        var result = await _sut.ProcessIncomingFileAsync(fileData);

        // Assert
        Assert.True(result.IsSuccess);
        _esRepo.Verify(r => r.AddPathAsync(content.Id.ToString(), _tempFilePath), Times.Once);
        _contentRepo.Verify(r => r.CreateAsync(It.IsAny<HashedContent>()), Times.Never);
    }

    [Fact]
    public async Task ProcessIncomingFileAsync_DuplicateFile_ReturnsDuplicateFile()
    {
        // Arrange
        var fileData = CreateFileData();
        var content = CreateHashedContent();
        var existingPath = CreateIndexedPath(content.Id, _tempFilePath);

        _pathRepo.Setup(r => r.GetByPathAsync(_tempFilePath)).ReturnsAsync((IndexedPath?)null);
        _contentRepo.Setup(r => r.GetHashedContentByHashAsync(It.IsAny<string>())).ReturnsAsync(content);
        _pathRepo.Setup(r => r.GetPathsLinkedToContentAsync(content.Id)).ReturnsAsync([existingPath]);

        // Act
        var result = await _sut.ProcessIncomingFileAsync(fileData);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(AppErrors.DuplicateFile, result.Error);
    }

    [Fact]
    public async Task ProcessIncomingFileAsync_NewFile_ExistingContent_IndexFails_RollsBackPath()
    {
        // Arrange
        var fileData = CreateFileData();
        var content = CreateHashedContent();
        var indexedPath = CreateIndexedPath(content.Id);
        var otherPath = CreateIndexedPath(content.Id, "C:/other/file.txt");

        _pathRepo.Setup(r => r.GetByPathAsync(_tempFilePath)).ReturnsAsync((IndexedPath?)null);
        _contentRepo.Setup(r => r.GetHashedContentByHashAsync(It.IsAny<string>())).ReturnsAsync(content);
        _pathRepo.Setup(r => r.GetPathsLinkedToContentAsync(content.Id)).ReturnsAsync([otherPath]);
        _pathRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>())).ReturnsAsync(indexedPath);
        _esRepo.Setup(r => r.AddPathAsync(It.IsAny<string>(), It.IsAny<string>())).ThrowsAsync(new Exception("ES down"));
        _pathRepo.Setup(r => r.DeleteAsync(It.IsAny<IndexedPath>())).Returns(Task.CompletedTask);

        // Act
        var result = await _sut.ProcessIncomingFileAsync(fileData);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal(AppErrors.IndexFailed, result.Error);
        _pathRepo.Verify(r => r.DeleteAsync(indexedPath), Times.Once);
        _contentRepo.Verify(r => r.DeleteAsync(It.IsAny<HashedContent>()), Times.Never);
    }

    // ----- FileNotIndexedAsync (public helper) -----

    [Fact]
    public async Task FileNotIndexedAsync_NewPath_CreatesAndReturns()
    {
        // Arrange
        var expected = NotIndexedPath.Create(_tempFilePath, NotIndexedPathType.File, FailureReason.IndexFailed);
        _notIndexedRepo.Setup(r => r.GetByPathAsync(_tempFilePath)).ReturnsAsync((NotIndexedPath?)null);
        _notIndexedRepo.Setup(r => r.CreateAsync(It.IsAny<NotIndexedPath>())).ReturnsAsync(expected);

        // Act
        var result = await _sut.FileNotIndexedAsync(_tempFilePath, NotIndexedPathType.File, FailureReason.IndexFailed);

        // Assert
        Assert.NotNull(result);
        _notIndexedRepo.Verify(r => r.CreateAsync(It.IsAny<NotIndexedPath>()), Times.Once);
    }

    [Fact]
    public async Task FileNotIndexedAsync_ExistingPath_ReturnsExistingWithoutCreate()
    {
        // Arrange
        var existing = NotIndexedPath.Create(_tempFilePath, NotIndexedPathType.File, FailureReason.IndexFailed);
        _notIndexedRepo.Setup(r => r.GetByPathAsync(_tempFilePath)).ReturnsAsync(existing);

        // Act
        var result = await _sut.FileNotIndexedAsync(_tempFilePath, NotIndexedPathType.File, FailureReason.IndexFailed);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(existing.Id, result.Id);
        _notIndexedRepo.Verify(r => r.CreateAsync(It.IsAny<NotIndexedPath>()), Times.Never);
    }
}
