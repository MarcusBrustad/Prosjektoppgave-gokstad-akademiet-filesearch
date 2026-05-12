using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace FileSearch.Tests.UnitTests.Core.Services;

public class ReconciliationWorkerServiceTests
{
    private readonly Mock<IHashedContentRepository> _contentRepo = new();
    private readonly Mock<IElasticsearchFileRepository> _esRepo = new();
    private readonly Mock<IIndexedPathRepository> _indexedPathRepo = new();
    private readonly Mock<IDeleteFileService>  _deleteFileService = new();
    private readonly Mock<ILogger<ReconciliationWorkerService>> _logger = new();
    private readonly Mock<IConfiguration> _configuration = new();
    private readonly ReconciliationWorkerService _sut;

    public ReconciliationWorkerServiceTests()
    {
        _configuration.Setup(c => c[It.IsAny<string>()]).Returns((string?)null);
        _indexedPathRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([]);
        _sut = new ReconciliationWorkerService(_contentRepo.Object,
            _indexedPathRepo.Object,
            _deleteFileService.Object,
            _esRepo.Object,
            _logger.Object,
            _configuration.Object);
    }

    private static HashedContent CreateContent() => HashedContent.Create("hash-" + Guid.NewGuid());

    private static FileDocument CreateDocument(string id) =>
        FileDocument.Create(["path/file.txt"], "content", id);

    // ----- In sync -----

    [Fact]
    public async Task ReconcileAsync_DbAndEsInSync_NoDeletesCalled()
    {
        // Arrange
        var content = CreateContent();
        var document = CreateDocument(content.Id.ToString());

        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([content]);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([document]);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _contentRepo.Verify(r => r.DeleteManyAsync(It.IsAny<IEnumerable<HashedContent>>()), Times.Never);
        _esRepo.Verify(r => r.DeleteManyAsync(It.IsAny<IEnumerable<string>>()), Times.Never);
    }

    [Fact]
    public async Task ReconcileAsync_BothEmpty_NoDeletesCalled()
    {
        // Arrange
        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([]);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([]);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _contentRepo.Verify(r => r.DeleteManyAsync(It.IsAny<IEnumerable<HashedContent>>()), Times.Never);
        _esRepo.Verify(r => r.DeleteManyAsync(It.IsAny<IEnumerable<string>>()), Times.Never);
    }

    // ----- DB orphans -----

    [Fact]
    public async Task ReconcileAsync_AllDbOrphans_DeletesAllFromDb()
    {
        // Arrange - DB has items, ES is empty
        var orphan = CreateContent();

        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([orphan]);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([]);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _contentRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<HashedContent>>(l => l.Single().Id == orphan.Id)), Times.Once);
        _esRepo.Verify(r => r.DeleteManyAsync(It.IsAny<IEnumerable<string>>()), Times.Never);
    }

    [Fact]
    public async Task ReconcileAsync_PartialDbOrphans_DeletesOnlyOrphans()
    {
        // Arrange - one synced content, one orphan in DB
        var synced = CreateContent();
        var orphan = CreateContent();
        var document = CreateDocument(synced.Id.ToString());

        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([synced, orphan]);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([document]);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _contentRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<HashedContent>>(l => l.Single().Id == orphan.Id)), Times.Once);
    }

    [Fact]
    public async Task ReconcileAsync_MultipleDbOrphans_DeletesAllInSingleCall()
    {
        // Arrange - 3 DB items, none in ES
        var orphans = Enumerable.Range(0, 3).Select(_ => CreateContent()).ToList();

        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(orphans);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([]);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _contentRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<HashedContent>>(l => l.Count() == 3)), Times.Once);
    }

    // ----- ES orphans -----

    [Fact]
    public async Task ReconcileAsync_AllEsOrphans_DeletesAllFromEs()
    {
        // Arrange - ES has items, DB is empty
        var orphanDoc = CreateDocument(Guid.NewGuid().ToString());

        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([]);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([orphanDoc]);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _esRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<string>>(ids => ids.Single() == orphanDoc.Id)), Times.Once);
        _contentRepo.Verify(r => r.DeleteManyAsync(It.IsAny<IEnumerable<HashedContent>>()), Times.Never);
    }

    [Fact]
    public async Task ReconcileAsync_PartialEsOrphans_DeletesOnlyOrphans()
    {
        // Arrange - one synced document, one orphan in ES
        var content = CreateContent();
        var syncedDoc = CreateDocument(content.Id.ToString());
        var orphanDoc = CreateDocument(Guid.NewGuid().ToString());

        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([content]);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([syncedDoc, orphanDoc]);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _esRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<string>>(ids => ids.Single() == orphanDoc.Id)), Times.Once);
    }

    [Fact]
    public async Task ReconcileAsync_MultipleEsOrphans_DeletesAllInSingleCall()
    {
        // Arrange - 3 ES items, none in DB
        var orphanDocs = Enumerable.Range(0, 3)
            .Select(_ => CreateDocument(Guid.NewGuid().ToString()))
            .ToList();

        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([]);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(orphanDocs);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _esRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<string>>(ids => ids.Count() == 3)), Times.Once);
    }

    // ----- Both have orphans -----

    [Fact]
    public async Task ReconcileAsync_OrphansInBoth_DeletesFromBoth()
    {
        // Arrange - DB and ES each have items the other doesn't know about
        var dbOrphan = CreateContent();
        var esOrphanDoc = CreateDocument(Guid.NewGuid().ToString());

        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([dbOrphan]);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([esOrphanDoc]);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _contentRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<HashedContent>>(l => l.Single().Id == dbOrphan.Id)), Times.Once);
        _esRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<string>>(ids => ids.Single() == esOrphanDoc.Id)), Times.Once);
    }

    [Fact]
    public async Task ReconcileAsync_SyncedAndOrphansInBoth_DeletesOnlyOrphans()
    {
        // Arrange - one synced pair, plus one orphan each side
        var synced = CreateContent();
        var dbOrphan = CreateContent();
        var syncedDoc = CreateDocument(synced.Id.ToString());
        var esOrphanDoc = CreateDocument(Guid.NewGuid().ToString());

        _contentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([synced, dbOrphan]);
        _esRepo.Setup(r => r.GetAllAsync()).ReturnsAsync([syncedDoc, esOrphanDoc]);

        // Act
        await _sut.ReconcileAsync();

        // Assert
        _contentRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<HashedContent>>(l =>
                l.Single().Id == dbOrphan.Id)), Times.Once);
        _esRepo.Verify(r => r.DeleteManyAsync(
            It.Is<IEnumerable<string>>(ids =>
                ids.Single() == esOrphanDoc.Id)), Times.Once);
    }
}
