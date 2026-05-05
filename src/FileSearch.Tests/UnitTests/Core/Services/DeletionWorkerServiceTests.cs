using FileSearch.Core.Configuration;
using FileSearch.Core.Errors;
using FileSearch.Core.Services;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace FileSearch.Tests.UnitTests.Core.Services;

public class DeletionWorkerServiceTests : IDisposable
{
    private readonly Mock<IDeleteFileService> _delFileService = new();
    private readonly Mock<ILogger<DeletionWorkerService>> _logger = new();
    private readonly Mock<IConfiguration> _configuration = new();
    private readonly DeletionWorkerService _sut;
    private readonly string _tempDir;

    public DeletionWorkerServiceTests()
    {
        _configuration.Setup(c => c[It.IsAny<string>()]).Returns((string?)null);
        _sut = new DeletionWorkerService(_delFileService.Object, _logger.Object, _configuration.Object);
        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);

        _delFileService
            .Setup(s => s.DeleteFileAsync(It.IsAny<string>()))
            .ReturnsAsync(Result.Success());
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
        GC.SuppressFinalize(this);
    }

    private IndexingOptions CreateOptions(string rootDir, HashSet<string>? extensions = null) => new()
    {
        RootDirectory = rootDir,
        IncludeSubDirectories = false,
        IndexInterval = 30,
        TargetExtensions = extensions ?? [".txt"]
    };

    // ----- Cancellation -----

    [Fact]
    public async Task StartWatchingAsync_CancelledBeforeStart_NeverCallsDeleteFileAsync()
    {
        // Arrange
        var options = CreateOptions(_tempDir);
        var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        // Act
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sut.StartWatchingAsync(options, cts.Token));

        // Assert
        _delFileService.Verify(s => s.DeleteFileAsync(It.IsAny<string>()), Times.Never);
    }

    // ----- File deletion events -----

    [Fact]
    public async Task StartWatchingAsync_FileDeleted_CallsDeleteFileAsync()
    {
        // Arrange
        var filePath = Path.Combine(_tempDir, "test.txt");
        await File.WriteAllTextAsync(filePath, "content");

        var options = CreateOptions(_tempDir);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        _delFileService
            .Setup(s => s.DeleteFileAsync(It.IsAny<string>()))
            .ReturnsAsync(Result.Success())
            .Callback<string>(_ => cts.Cancel());

        // Act
        var watchTask = _sut.StartWatchingAsync(options, cts.Token);
        await Task.Delay(300); // allow FileSystemWatcher to initialise
        File.Delete(filePath);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => watchTask);

        // Assert
        _delFileService.Verify(s => s.DeleteFileAsync(It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task StartWatchingAsync_FileDeleted_PassesCorrectPathToDeleteFileAsync()
    {
        // Arrange
        var filePath = Path.Combine(_tempDir, "document.txt");
        await File.WriteAllTextAsync(filePath, "content");

        var options = CreateOptions(_tempDir);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        string? capturedPath = null;

        _delFileService
            .Setup(s => s.DeleteFileAsync(It.IsAny<string>()))
            .ReturnsAsync(Result.Success())
            .Callback<string>(p => { capturedPath = p; cts.Cancel(); });

        // Act
        var watchTask = _sut.StartWatchingAsync(options, cts.Token);
        await Task.Delay(300);
        File.Delete(filePath);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => watchTask);

        // Assert
        Assert.Equal(filePath, capturedPath);
    }

    [Fact]
    public async Task StartWatchingAsync_MultipleFilesDeleted_CallsDeleteFileAsyncForEach()
    {
        // Arrange
        var files = new[]
        {
            Path.Combine(_tempDir, "a.txt"),
            Path.Combine(_tempDir, "b.txt"),
            Path.Combine(_tempDir, "c.txt"),
        };
        foreach (var f in files)
            await File.WriteAllTextAsync(f, "content");

        var options = CreateOptions(_tempDir);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        int callCount = 0;

        _delFileService
            .Setup(s => s.DeleteFileAsync(It.IsAny<string>()))
            .ReturnsAsync(Result.Success())
            .Callback<string>(_ =>
            {
                if (Interlocked.Increment(ref callCount) == files.Length)
                    cts.Cancel();
            });

        // Act
        var watchTask = _sut.StartWatchingAsync(options, cts.Token);
        await Task.Delay(300);
        foreach (var f in files)
            File.Delete(f);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => watchTask);

        // Assert
        Assert.Equal(files.Length, callCount);
    }

    [Fact]
    public async Task StartWatchingAsync_NonMatchingExtensionDeleted_DoesNotCallDeleteFileAsync()
    {
        // Arrange - create a .log file, watcher is only set up for .txt
        var filePath = Path.Combine(_tempDir, "output.log");
        await File.WriteAllTextAsync(filePath, "content");

        var options = CreateOptions(_tempDir, extensions: [".txt"]);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(800));

        // Act
        var watchTask = _sut.StartWatchingAsync(options, cts.Token);
        await Task.Delay(300);
        File.Delete(filePath);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => watchTask);

        // Assert - watcher filtered out the .log file, so delete was never called
        _delFileService.Verify(s => s.DeleteFileAsync(It.IsAny<string>()), Times.Never);
    }
}
