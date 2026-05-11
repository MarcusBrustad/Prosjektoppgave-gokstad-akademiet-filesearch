using FileSearch.Core.Configuration;
using FileSearch.Core.DTOs;
using FileSearch.Core.Services;
using FileSearch.Core.Services.Interfaces;
using Filesearch.Domain.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace FileSearch.Tests.UnitTests.Core.Services;

public class IndexingWorkerServiceTests : IDisposable
{
    private readonly Mock<IFileProcessingService> _processingService = new();
    private readonly Mock<ILogger<IndexingWorkerService>> _logger = new();
    private readonly Mock<IConfiguration> _configuration = new();
    private readonly IndexingWorkerService _sut;
    private readonly string _tempDir;

    public IndexingWorkerServiceTests()
    {
        _configuration.Setup(c => c[It.IsAny<string>()]).Returns((string?)null);
        _sut = new IndexingWorkerService(_processingService.Object, _logger.Object, _configuration.Object);

        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);

        _processingService
            .Setup(s => s.ProcessIncomingFileAsync(It.IsAny<FileData>()))
            .ReturnsAsync(FileProcessedDto.FromIndexedPath(
                IndexedPath.Create("file.txt", DateTime.UtcNow, Guid.NewGuid())));

        _processingService
            .Setup(s => s.FileNotIndexedAsync(It.IsAny<string>(), It.IsAny<NotIndexedPathType>(), It.IsAny<FailureReason>()))
            .ReturnsAsync((NotIndexedPath?)null);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
        GC.SuppressFinalize(this);
    }

    private static IndexingOptions CreateOptions(
        string rootDir,
        bool includeSub = false,
        HashSet<string>? extensions = null) => new()
    {
        RootDirectory = rootDir,
        IncludeSubDirectories = includeSub,
        IndexInterval = 30,
        TargetExtensions = extensions ?? [".txt"]
    };

    [Fact]
    public async Task RunIndexingAsync_ProcessesFilesWithMatchingExtension()
    {
        // Arrange
        await File.WriteAllTextAsync(Path.Combine(_tempDir, "doc.txt"), "content");
        var options = CreateOptions(_tempDir);

        // Act
        await _sut.RunIndexingAsync(options, CancellationToken.None);

        // Assert
        _processingService.Verify(s => s.ProcessIncomingFileAsync(It.IsAny<FileData>()), Times.Once);
    }

    [Fact]
    public async Task RunIndexingAsync_SkipsUnsupportedExtension_CallsFileNotIndexed()
    {
        // Arrange
        await File.WriteAllTextAsync(Path.Combine(_tempDir, "app.exe"), "binary");
        var options = CreateOptions(_tempDir, extensions: [".txt"]);

        // Act
        await _sut.RunIndexingAsync(options, CancellationToken.None);

        // Assert
        _processingService.Verify(s => s.FileNotIndexedAsync(
            It.IsAny<string>(),
            NotIndexedPathType.File,
            FailureReason.UnsupportedExtension), Times.Once);
        _processingService.Verify(s => s.ProcessIncomingFileAsync(It.IsAny<FileData>()), Times.Never);
    }

    [Fact]
    public async Task RunIndexingAsync_MixedExtensions_ProcessesOnlyMatching()
    {
        // Arrange
        await File.WriteAllTextAsync(Path.Combine(_tempDir, "doc.txt"), "content");
        await File.WriteAllTextAsync(Path.Combine(_tempDir, "doc.md"), "content");
        await File.WriteAllTextAsync(Path.Combine(_tempDir, "app.exe"), "binary");
        var options = CreateOptions(_tempDir, extensions: [".txt", ".md"]);

        // Act
        await _sut.RunIndexingAsync(options, CancellationToken.None);

        // Assert
        _processingService.Verify(s => s.ProcessIncomingFileAsync(It.IsAny<FileData>()), Times.Exactly(2));
        _processingService.Verify(s => s.FileNotIndexedAsync(
            It.IsAny<string>(),
            NotIndexedPathType.File,
            FailureReason.UnsupportedExtension), Times.Once);
    }

    [Fact]
    public async Task RunIndexingAsync_Recursive_ProcessesSubdirectoryFiles()
    {
        // Arrange
        var subDir = Path.Combine(_tempDir, "sub");
        Directory.CreateDirectory(subDir);
        await File.WriteAllTextAsync(Path.Combine(_tempDir, "root.txt"), "content");
        await File.WriteAllTextAsync(Path.Combine(subDir, "sub.txt"), "content");
        var options = CreateOptions(_tempDir, includeSub: true);

        // Act
        await _sut.RunIndexingAsync(options, CancellationToken.None);

        // Assert
        _processingService.Verify(s => s.ProcessIncomingFileAsync(It.IsAny<FileData>()), Times.Exactly(2));
    }

    [Fact]
    public async Task RunIndexingAsync_NotRecursive_IgnoresSubdirectoryFiles()
    {
        // Arrange
        var subDir = Path.Combine(_tempDir, "sub");
        Directory.CreateDirectory(subDir);
        await File.WriteAllTextAsync(Path.Combine(_tempDir, "root.txt"), "content");
        await File.WriteAllTextAsync(Path.Combine(subDir, "sub.txt"), "content");
        var options = CreateOptions(_tempDir, includeSub: false);

        // Act
        await _sut.RunIndexingAsync(options, CancellationToken.None);

        // Assert
        _processingService.Verify(s => s.ProcessIncomingFileAsync(It.IsAny<FileData>()), Times.Once);
    }

    [Fact]
    public async Task RunIndexingAsync_EmptyDirectory_DoesNotCallProcessing()
    {
        // Arrange
        var options = CreateOptions(_tempDir);

        // Act
        await _sut.RunIndexingAsync(options, CancellationToken.None);

        // Assert
        _processingService.Verify(s => s.ProcessIncomingFileAsync(It.IsAny<FileData>()), Times.Never);
        _processingService.Verify(s => s.FileNotIndexedAsync(
            It.IsAny<string>(), It.IsAny<NotIndexedPathType>(), It.IsAny<FailureReason>()), Times.Never);
    }

    [Fact]
    public async Task RunIndexingAsync_CancelledBeforeStart_DoesNotProcessAnyFiles()
    {
        // Arrange
        await File.WriteAllTextAsync(Path.Combine(_tempDir, "file.txt"), "content");
        var options = CreateOptions(_tempDir);
        var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act
        await _sut.RunIndexingAsync(options, cts.Token);

        // Assert
        _processingService.Verify(s => s.ProcessIncomingFileAsync(It.IsAny<FileData>()), Times.Never);
    }

    [Fact]
    public async Task RunIndexingAsync_ReturnsSuccess()
    {
        // Arrange
        var options = CreateOptions(_tempDir);

        // Act
        var result = await _sut.RunIndexingAsync(options, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
    }
}
