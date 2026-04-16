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


    public FileProcessingServiceTest()
    {
        _hashedContentRepo = new Mock<IHashedContentRepository>();
        _esRepo = new Mock<IElasticsearchFileRepository>();
        _titleRepo = new Mock<ITitleRepository>();
        _s3Repo = new Mock<IS3Repository>();
        _logger = new Mock<ILogger<FileProcessingService>>();
        _sut = CreateService();
    }
    
    private FileProcessingService CreateService() => new FileProcessingService(
        _hashedContentRepo.Object,
        _esRepo.Object,
        _titleRepo.Object,
        _s3Repo.Object,
        _logger.Object);

    private HashedContent CreateHashedContent(string? content) => HashedContent.Create(content ?? "content");
    private Title CreateTitle(Guid contentId, string? fileName) => Title.Create(fileName ?? "title", contentId);
    private FileDocument CreateFile(List<string>? titles, )
    [Fact]
    public async Task ProcessIncomingFileAsync_DuplicateFile()
    {
        // Arrange
        

        // Act

        // Assert
    }
}