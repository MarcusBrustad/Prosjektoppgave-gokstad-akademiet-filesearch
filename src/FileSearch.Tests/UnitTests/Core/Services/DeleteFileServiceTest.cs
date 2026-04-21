using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;
using Moq;

namespace FileSearch.Tests.UnitTests.Core.Services;

public class DeleteFileServiceTest
{
    private readonly Mock<IHashedContentRepository> _contentRepo;
    private readonly Mock<IElasticsearchFileRepository> _esRepo;
    private readonly Mock<IIndexedPathRepository> _titleRepo;
    private readonly Mock<IS3Repository> _s3Repo;
    private readonly Mock<ILogger<DeleteFileService>> _logger;
    private readonly DeleteFileService _sut;
    private readonly FileData _defaultFile;


    public DeleteFileServiceTest()
    {
        _contentRepo = new Mock<IHashedContentRepository>();
        _esRepo = new Mock<IElasticsearchFileRepository>();
        _titleRepo = new Mock<IIndexedPathRepository>();
        _s3Repo = new Mock<IS3Repository>();
        _logger = new Mock<ILogger<DeleteFileService>>();
        
        _sut = CreateService();
        _defaultFile = CreateFileData();
    }
    
    // --- Service setup ---

    private DeleteFileService CreateService() => new(
        _contentRepo.Object,
        _titleRepo.Object,
        _s3Repo.Object,
        _esRepo.Object,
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

    // ----- DeleteFileAsync Tests -----

    [Fact]
    public async Task DeleteFileAsync_Success()
    {
        // Arrange
        var content = CreateHashedContent();
        var title = CreateTitle(content.Id);
        
        _contentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(It.IsAny<Guid>()))
            .ReturnsAsync([title]);

        _esRepo.Setup(r => r.DeleteFileAsync(It.IsAny<string>()));
        _s3Repo.Setup(r => r.DeleteAsync(It.IsAny<string>()));
        _titleRepo.Setup(r => r.DeleteMultipleAsync(It.IsAny<List<IndexedPath>>()));
        _contentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()));

        // Act
        var result = await _sut.DeleteFileAsync(content.Id.ToString());

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
    }
    
    [Fact]
    public async Task DeleteFileAsync_FileNotFound()
    {
        // Arrange
        var content = CreateHashedContent();
        
        _contentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(It.IsAny<Guid>()))
            .ReturnsAsync(new List<IndexedPath>());

        // Act
        var result = await _sut.DeleteFileAsync(content.Id.ToString());

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.FileNotFound, result.Error);
    }
    
    [Fact]
    public async Task DeleteFileAsync_DeletionFailed()
    {
        // Arrange
        var content = CreateHashedContent();
        var title = CreateTitle(content.Id);
        
        _contentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(It.IsAny<Guid>()))
            .ReturnsAsync([title]);

        _esRepo.Setup(r => r.DeleteFileAsync(It.IsAny<string>()));
        _s3Repo.Setup(r => r.DeleteAsync(It.IsAny<string>()));
        _titleRepo.Setup(r => r.DeleteMultipleAsync(It.IsAny<List<IndexedPath>>()));
        _contentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()))
            .ThrowsAsync(new Exception("Failed to delete file"));

        // Act
        var result = await _sut.DeleteFileAsync(content.Id.ToString());

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.FileDeletionFailed, result.Error);
    }
    
    // ----- DeleteTitleAsync -----
    [Fact]
    public async Task DeleteTitleAsync_MultipleLinkedtitlesSuccess()
    {
        // Arrange
        var content = CreateHashedContent();
        var title = CreateTitle(content.Id);
        var title2 = CreateTitle();
        
        _contentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(It.IsAny<Guid>()))
            .ReturnsAsync([title, title2]);
        
        _esRepo.Setup(r => r.DeleteTitleAsync(It.IsAny<string>(), title.FilePath));
        _titleRepo.Setup(r => r.DeleteAsync(It.IsAny<IndexedPath>()));

        // Act
        var result = await _sut.DeleteTitleAsync(content.Id.ToString(), title.FilePath);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task DeleteTitleAsync_FileNotFound()
    {
        // Arrange
        var content = CreateHashedContent();
        
        _contentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(It.IsAny<Guid>()))
            .ReturnsAsync(new List<IndexedPath>());
        
        // Act
        var result = await _sut.DeleteTitleAsync(content.Id.ToString(), "testname.txt");

        // Assert
        Assert.NotNull(result);
        Assert.Equal(AppErrors.FileNotFound, result.Error);
    }
    
    [Fact]
    public async Task DeleteTitleAsync_OneLinkedTitleSuccess()
    {
        // Arrange
        var content = CreateHashedContent();
        var title = CreateTitle(content.Id);
        
        _contentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(content);
        _titleRepo.Setup(r => r.GetTitlesLinkedToContentAsync(It.IsAny<Guid>()))
            .ReturnsAsync([title]);
        
        _esRepo.Setup(r => r.DeleteTitleAsync(It.IsAny<string>(), title.FilePath));
        _s3Repo.Setup(r => r.DeleteAsync(It.IsAny<string>()));
        _titleRepo.Setup(r => r.DeleteMultipleAsync(It.IsAny<List<IndexedPath>>()));
        _contentRepo.Setup(r => r.DeleteAsync(It.IsAny<HashedContent>()));

        // Act
        var result = await _sut.DeleteTitleAsync(content.Id.ToString(), title.FilePath);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.IsSuccess);
    }
}