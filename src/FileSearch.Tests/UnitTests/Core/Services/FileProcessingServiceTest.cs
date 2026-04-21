using FileSearch.Core.DTOs;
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
    private readonly Mock<IIndexedPathRepository> _titleRepo;
    private readonly Mock<IS3Repository> _s3Repo;
    private readonly Mock<ILogger<FileProcessingService>> _logger;
    private readonly FileProcessingService _sut;
    private readonly FileData _defaultFile;


    public FileProcessingServiceTest()
    {
        _hashedContentRepo = new Mock<IHashedContentRepository>();
        _esRepo = new Mock<IElasticsearchFileRepository>();
        _titleRepo = new Mock<IIndexedPathRepository>();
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

    private IndexedPath CreateTitle(Guid? contentId = null, string? fileName = null) =>
        IndexedPath.Create(fileName ?? _defaultFile.FileName, contentId ?? Guid.NewGuid());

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
        _titleRepo.Setup(r => r.GetPathsLinkedToContentAsync(existingContent.Id))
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
        _titleRepo.Setup(r => r.GetPathsLinkedToContentAsync(existingContent.Id))
            .ReturnsAsync([]);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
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
        _titleRepo.Setup(r => r.GetPathsLinkedToContentAsync(existingContent.Id))
            .ReturnsAsync([]);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ReturnsAsync(title);
        _esRepo.Setup(r => r.AddPathAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new Exception("Failed to index file"));
        _titleRepo.Setup(r => r.DeleteAsync(It.IsAny<IndexedPath>()));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.IndexFailed, result.Error);
    }
    
    [Fact]
    public async Task ProcessIncomingFileAsync_OnlyTitleRollbackFailed()
    {
        // Arrange
        var existingContent = CreateHashedContent();
        var title = CreateTitle(existingContent.Id);
        
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync(existingContent);
        _titleRepo.Setup(r => r.GetPathsLinkedToContentAsync(existingContent.Id))
            .ReturnsAsync([]);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ReturnsAsync(title);
        _esRepo.Setup(r => r.AddPathAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new Exception("Failed to index file"));
        _titleRepo.Setup(r => r.DeleteAsync(It.IsAny<IndexedPath>()))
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
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ThrowsAsync(new Exception("Database connection failed"));
        _hashedContentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.FileProcessingFailed, result.Error);
    }


    [Fact]
    public async Task ProcessIncomingFileAsync_FullFileFailedToAddTitleDbRollbackFailed()
    {
        // Arrange
        var content = CreateHashedContent();
        var title = CreateTitle();


        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync((HashedContent?)null);
        _hashedContentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ThrowsAsync(new Exception("Database connection failed"));
        _hashedContentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()))
            .ThrowsAsync(new Exception("failed rollback"));


        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.RollbackFailed, result.Error);
    }

    [Fact]
    public async Task ProcessIncomingFileAsync_FullFileFailedToAddFileToBucketRollbackIsFine()
    {
        // Arrange
        var content = CreateHashedContent();
        var s3Key = content.Id.ToString();
        var title = CreateTitle();
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync((HashedContent?)null);
        _hashedContentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ReturnsAsync(title);
        _s3Repo.Setup(r => r.UploadAsync(It.IsAny<FileData>(), It.IsAny<Guid>()))
            .ThrowsAsync(new Exception("Failed to add file to bucket"));
        _titleRepo.Setup(r => r.DeleteAsync(It.IsAny<IndexedPath>()));
        _hashedContentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.FileProcessingFailed, result.Error);
    }
    
    [Fact]
    public async Task ProcessIncomingFileAsync_FullFileFailedToAddFileToBucketRollbackFailed()
    {
        // Arrange
        var content = CreateHashedContent();
        var title = CreateTitle();
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync((HashedContent?)null);
        _hashedContentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ReturnsAsync(title);
        _s3Repo.Setup(r => r.UploadAsync(It.IsAny<FileData>(), It.IsAny<Guid>()))
            .ThrowsAsync(new Exception("Failed to add file to bucket"));
        _titleRepo.Setup(r => r.DeleteAsync(It.IsAny<IndexedPath>()));
        _hashedContentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()))
            .ThrowsAsync(new Exception("Failed to rollback"));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.RollbackFailed, result.Error);
    }
    
    [Fact]
    public async Task ProcessIncomingFileAsync_FullFileFailedToAddFileToIndexRollbackIsFine()
    {
        // Arrange
        var content = CreateHashedContent();
        var s3Key = content.Id.ToString();
        var title = CreateTitle();
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync((HashedContent?)null);
        _hashedContentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ReturnsAsync(title);
        _s3Repo.Setup(r => r.UploadAsync(It.IsAny<FileData>(), It.IsAny<Guid>()))
            .ReturnsAsync(s3Key);
        _esRepo.Setup(r => r.IndexFileAsync(It.IsAny<FileDocument>()))
            .ThrowsAsync(new Exception("Failed to index file"));
        _titleRepo.Setup(r => r.DeleteAsync(It.IsAny<IndexedPath>()));
        _hashedContentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()));
        _s3Repo.Setup(r => r.DeleteAsync(It.IsAny<string>()));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.IndexFailed, result.Error);
    }
    
    [Fact]
    public async Task ProcessIncomingFileAsync_FullFileFailedToAddFileToIndexRollbackFailed()
    {
        // Arrange
        var content = CreateHashedContent();
        var s3Key = content.Id.ToString();
        var title = CreateTitle();
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync((HashedContent?)null);
        _hashedContentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ReturnsAsync(title);
        _s3Repo.Setup(r => r.UploadAsync(It.IsAny<FileData>(), It.IsAny<Guid>()))
            .ReturnsAsync(s3Key);
        _esRepo.Setup(r => r.IndexFileAsync(It.IsAny<FileDocument>()))
            .ThrowsAsync(new Exception("Failed to index file"));
        _titleRepo.Setup(r => r.DeleteAsync(It.IsAny<IndexedPath>()));
        _hashedContentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()));
        _s3Repo.Setup(r => r.DeleteAsync(It.IsAny<string>()))
            .ThrowsAsync(new Exception("Failed to rollback bucket"));

        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.RollbackFailed, result.Error);
    }

    // ----- Happy Paths -----
    [Fact]
    public async Task ProcessIncomingFileAsync_FullFileEverythingWorks()
    {
        // Arrange
        var content = CreateHashedContent();
        var s3Key = content.Id.ToString();
        var title = CreateTitle();
        var fileDocument = CreateFileDocument();
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync((HashedContent?)null);
        _hashedContentRepo.Setup(r => r.CreateAsync(It.IsAny<HashedContent>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ReturnsAsync(title);
        _s3Repo.Setup(r => r.UploadAsync(It.IsAny<FileData>(), It.IsAny<Guid>()))
            .ReturnsAsync(s3Key);
        _esRepo.Setup(r => r.IndexFileAsync(It.IsAny<FileDocument>()))
            .ReturnsAsync(fileDocument);
        var dto = FileProcessedDto.FromIndexedPath(title);
        
        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(dto.Id, result.Value.Id);
    }
    
    [Fact]
    public async Task ProcessIncomingFileAsync_OnlyTitleEverythingWorks()
    {
        // Arrange
        var existingContent = CreateHashedContent();
        var title = CreateTitle();
        
        _hashedContentRepo.Setup(r => r.GetHashedContentByHash(It.IsAny<string>()))
            .ReturnsAsync(existingContent);
        _titleRepo.Setup(r => r.CreateAsync(It.IsAny<IndexedPath>()))
            .ReturnsAsync(title);
        _esRepo.Setup(r => r.AddPathAsync(It.IsAny<string>(), It.IsAny<string>()));
        var dto = FileProcessedDto.FromIndexedPath(title);
        
        // Act
        var result = await _sut.ProcessIncomingFileAsync(_defaultFile);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(dto.Id, result.Value.Id);
    }
}