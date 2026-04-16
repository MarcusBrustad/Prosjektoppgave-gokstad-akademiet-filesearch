using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services;
using Microsoft.Extensions.Logging;
using Moq;

namespace FileSearch.Tests.UnitTests.Core.Services;

public class FileProcessingServiceTest
{
    private readonly Mock<IHashedContentRepository> _hashedContentRepo;
    private readonly Mock<IElasticsearchFileRepository> _esRepo;
    private readonly Mock<ITitleRepository> _titleRepo;
    private readonly Mock<IS3Repository> _s3Repo;
    private readonly Mock<ILogger<FileProcessingService>> _logger;
    private readonly FileProcessingService _sut;
    private readonly FileData _defaultFile;


    public FileProcessingServiceTest()
    {
        _hashedContentRepo = new Mock<IHashedContentRepository>();
        _esRepo = new Mock<IElasticsearchFileRepository>();
        _titleRepo = new Mock<ITitleRepository>();
        _s3Repo = new Mock<IS3Repository>();
        _logger = new Mock<ILogger<FileProcessingService>>();
        
        _sut = CreateService();
        _defaultFile = CreateFileData();
    }
    
    // --- Service setup ---

    private FileProcessingService CreateService() => new(
        _hashedContentRepo.Object,
        _esRepo.Object,
        _titleRepo.Object,
        _s3Repo.Object,
        _logger.Object);

    // --- Test data ---

    private FileData CreateFileData(string? fileName = null, Stream? contentStream = null, string? contentType = null) =>
        FileData.Create(fileName ?? "testfile.txt", contentStream ?? CreateStream(), contentType ?? "text/plain");

    private MemoryStream CreateStream(string? content = null) =>
        new(System.Text.Encoding.UTF8.GetBytes(content ?? "content"));

    private HashedContent CreateHashedContent(string? content = null) => HashedContent.Create(content ?? "content");

    private Title CreateTitle(Guid? contentId = null, string? fileName = null) =>
        Title.Create(fileName ?? _defaultFile.FileName, contentId ?? Guid.NewGuid());

    private FileDocument CreateFileDocument(List<string>? titles = null, string? content = null, string? contentHash = null, string? s3Key = null) =>
        FileDocument.Create(titles ?? [], content ?? "content", contentHash ?? "content", s3Key ?? "key");
    
    // ----- Unhappy path TitleOnly -----
    [Fact]
    public async Task ProcessIncomingFileAsync_OnlyTitleDuplicateFile()
    {
        // Arrange
        
        var existingContent = CreateHashedContent();
        var existingTitle = CreateTitle(contentId: existingContent.Id);
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync(existingContent);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(existingContent.Id))
            .ReturnsAsync([existingTitle]);
        
        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.DuplicateFile, result.Error);
    }

    [Fact]
    public async Task ProcessIncomingFileAsync_OnlyTitleFailsToAddTitleDb()
    {
        // Arrange
        var existingContent = CreateHashedContent();
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync(existingContent);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(existingContent.Id))
            .ReturnsAsync([]);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<Title>()))
            .ThrowsAsync(new Exception("Database connection failed"));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.FileProcessingFailed, result.Error);
    }


    [Fact]
    public async Task ProcessIncomingFileAsync_OnlyTitleFailsToAddTitleIndex()
    {
        // Arrange
        var existingContent = CreateHashedContent();
        var title = CreateTitle(existingContent.Id);
        
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync(existingContent);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(existingContent.Id))
            .ReturnsAsync([]);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<Title>()))
            .ReturnsAsync(title);
        _esRepo.Setup(r => r.AddTitleAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new Exception("Failed to index file"));
        _titleRepo.Setup(r => r.DeleteAsync(It.IsAny<Title>()));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.IndexFailed, result.Error);
    }
    
    [Fact]
    public async Task ProcessIncomingFileAsync_OnlyTitleRollbackFails()
    {
        // Arrange
        var existingContent = CreateHashedContent();
        var title = CreateTitle(existingContent.Id);
        
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync(existingContent);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(existingContent.Id))
            .ReturnsAsync([]);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<Title>()))
            .ReturnsAsync(title);
        _esRepo.Setup(r => r.AddTitleAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new Exception("Failed to index file"));
        _titleRepo.Setup(r => r.DeleteAsync(It.IsAny<Title>()))
            .ThrowsAsync(new Exception("failed rollback"));
        
        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.RollbackFailed, result.Error);
    }
    
    // ----- Unhappy path Fullfile -----

    [Fact]
    public async Task ProcessIncomingFileAsync_FullFileFailedToAddContentDb()
    {
        // Arrange
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync((HashedContent?)null);
        _hashedContentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>()))
            .ThrowsAsync(new Exception("Database connection failed"));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.FileProcessingFailed, result.Error);
    }

    [Fact]
    public async Task ProcessIncomingFileAsync_FullFileFailedToAddTitleDbRollbackIsFine()
    {
        // Arrange
        var content = CreateHashedContent();
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync((HashedContent?)null);
        _hashedContentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<Title>()))
            .ThrowsAsync(new Exception("Database connection failed"));
        _hashedContentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.FileProcessingFailed, result.Error);
    }


    [Fact]
    public async Task ProcessIncomingFileAsync_FullFileFailedToAddTitleDbRollbackFails()
    {
        // Arrange
        var content = CreateHashedContent();
        var title = CreateTitle();
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync((HashedContent?)null);
        _hashedContentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<Title>()))
            .ThrowsAsync(new Exception("Database connection failed"));
        _hashedContentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()))
            .ThrowsAsync(new Exception("failed rollback"));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.RollbackFailed, result.Error);
    }
}