using System.Security.Cryptography;
using FileSearch.Core.DTOs;
using FileSearch.Core.Errors;
using FileSearch.Core.Models;
using FileSearch.Core.Repository.Interfaces;
using FileSearch.Core.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace FileSearch.Core.Services;

public class FileProcessingService(
    IHashedContentRepository hashedContentRepository,
    IElasticsearchFileRepository esRepository,
    IIndexedPathRepository indexedPathRepository,
    INotIndexedPathRepository notIndexedPathRepository,
    ILogger<FileProcessingService> logger)
    : IFileProcessingService
{
    private static readonly HashSet<string> BinaryExtensions =
        [".pdf", ".docx", ".xlsx", ".pptx", ".odt"];

    private static bool IsBinaryFile(string filePath) =>
        BinaryExtensions.Contains(Path.GetExtension(filePath).ToLowerInvariant());
    
    // --- Pipeline ---
    
    public async Task<Result<FileProcessedDto>> ProcessIncomingFileAsync(FileData file)
    {
        logger.LogDebug("Processing file: {FilePath}", file.FilePath);
        var context = new FileProcessingContext(file);
        try
        {
            await SetIndexedPathAsync(context);
            if (context.IndexedPath is null)
            {
                await SetFileContentAsync(context);
                await SetContentHashAsync(context);
                await SetHashedContentAsync(context);

                if (context.HashedContent is not null)
                {
                    logger.LogInformation(
                        "Duplicate content for '{FilePath}' — same hash as HashedContent {Id}. Adding path only.",
                        file.FilePath, context.HashedContent.Id);
                    return await ProcessOnlyPathAsync(context);
                }

                logger.LogDebug("New file — full index: {FilePath}", file.FilePath);
                return await ProcessFullFileAsync(context);
            }

            if (context.IndexedPath.LastWriteTime == context.FileData.LastWriteTime)
            {
                logger.LogDebug("File unchanged: {FilePath}", file.FilePath);
                return FileProcessedDto.Unchanged(file.FilePath);
            }

            await SetFileContentAsync(context);
            await SetContentHashAsync(context);
            await SetHashedContentAsync(context);

            if (context.HashedContent?.ContentHash != context.ContentHash)
            {
                logger.LogDebug("Content changed — reindexing: {FilePath}", file.FilePath);
                return await ProcessReindexAsync(context);
            }

            logger.LogDebug("Same content, updated write-time only: {FilePath}", file.FilePath);
            await UpdateLastWriteTimeAsync(context);
            return FileProcessedDto.FromIndexedPath(context.IndexedPath);

        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing file {File}", file.FilePath);
            await FileNotIndexedAsync(file.FilePath, NotIndexedPathType.File,  FailureReason.FileProcessingFailed);
            return AppErrors.FileProcessingFailed;
        }
    }

    private async Task<Result<FileProcessedDto>> ProcessFullFileAsync(FileProcessingContext context)
    {
        await AddHashedContentToDbAsync(context);
        await AddFilePathToDbAsync(context);
        if (context.IndexedPath is null)
        {
            await FileNotIndexedAsync(context.FileData.FilePath, NotIndexedPathType.File, FailureReason.FileProcessingFailed);
            await RollbackFullFileAsync(context);
            return AppErrors.FileProcessingFailed;
        }
        
        await AddFileToIndexAsync(context);
        if (context.Document is null)
        {
            await FileNotIndexedAsync(context.FileData.FilePath, NotIndexedPathType.File, FailureReason.IndexFailed);
            await RollbackFullFileAsync(context);
            return AppErrors.IndexFailed;
        }
        return FileProcessedDto.FromIndexedPath(context.IndexedPath);
    }

    private async Task<Result<FileProcessedDto>> ProcessOnlyPathAsync(FileProcessingContext context)
    {
        await SetLinkedPathsAsync(context);
        logger.LogDebug(
            "HashedContent {Id} already has {Count} linked path(s): [{Paths}]",
            context.HashedContent!.Id,
            context.LinkedPaths.Count,
            string.Join(", ", context.LinkedPaths.Select(p => Path.GetFileName(p.FilePath))));

        if (context.LinkedPaths.Any(t => t.FilePath == context.FileData.FilePath))
        {
            logger.LogInformation("Path already registered as duplicate, skipping: {FilePath}", context.FileData.FilePath);
            return AppErrors.DuplicateFile;
        }

        await AddFilePathToDbAsync(context);
        if (context.IndexedPath is null)
        {
            await FileNotIndexedAsync(context.FileData.FilePath, NotIndexedPathType.File,
                FailureReason.FileProcessingFailed);
            return AppErrors.FileProcessingFailed;
        }

        logger.LogDebug(
            "Sending AddPath to ES — document id={Id}, new path='{FilePath}'",
            context.HashedContent!.Id, context.FileData.FilePath);

        await AddPathToIndexAsync(context);
        if (!context.PathAddedToIndex)
        {
            logger.LogError(
                "AddPath to ES failed for '{FilePath}' (HashedContent {Id}) — rolling back DB entry",
                context.FileData.FilePath, context.HashedContent!.Id);
            await FileNotIndexedAsync(context.FileData.FilePath, NotIndexedPathType.File, FailureReason.IndexFailed);
            await RollbackPathAsync(context);
            return AppErrors.IndexFailed;
        }

        logger.LogInformation(
            "Duplicate path linked successfully: '{FilePath}' → HashedContent {Id}",
            context.FileData.FilePath, context.HashedContent!.Id);
        return FileProcessedDto.FromIndexedPath(context.IndexedPath);
    }
    
    private async Task<Result<FileProcessedDto>> ProcessReindexAsync(FileProcessingContext context)
    {
        await SetLinkedPathsAsync(context);
        if (context.LinkedPaths.Count > 1)
        {
            var pathSnapshot = context.IndexedPath!;
            await RemoveIndexedPathAsync(context);

            if (!await RemovePathFromIndexAsync(context.HashedContent!.Id.ToString(), context.FileData.FilePath))
            {
                await FileNotIndexedAsync(context.FileData.FilePath, NotIndexedPathType.File, FailureReason.FileDeletionFailed);
                context.IndexedPath = await indexedPathRepository.CreateAsync(pathSnapshot);
                return AppErrors.FileDeletionFailed;
            }
            return await ProcessFullFileAsync(context);
        }

        var originalContent = context.HashedContent!;
        var originalPath = context.IndexedPath!;

        await UpdateHashedContentAsync(context);
        await UpdateLastWriteTimeAsync(context);
        
        await AddFileToIndexAsync(context);
        if (context.Document is null)
        {
            await RollbackReindexAsync(originalContent, originalPath);
            await FileNotIndexedAsync(context.FileData.FilePath, NotIndexedPathType.File, FailureReason.IndexFailed);
            return AppErrors.IndexFailed;
        }
        return FileProcessedDto.FromIndexedPath(context.IndexedPath!);
    }
    
    // --- Set ---
    
    private async Task SetIndexedPathAsync(FileProcessingContext context)
    {
        context.IndexedPath = await indexedPathRepository.GetByPathAsync(context.FileData.FilePath);
    }

    private async Task SetFileContentAsync(FileProcessingContext context)
    {
        if (IsBinaryFile(context.FileData.FilePath))
        {
            context.FileContentBytes = await File.ReadAllBytesAsync(context.FileData.FilePath);
            context.IsBinary = true;
            return;
        }
        context.FileContent = await File.ReadAllTextAsync(context.FileData.FilePath);
    }


    private Task SetContentHashAsync(FileProcessingContext context)
    {
        var bytes = context.IsBinary
            ? context.FileContentBytes
            : System.Text.Encoding.UTF8.GetBytes(context.FileContent!);
        if (bytes != null) context.ContentHash = Convert.ToHexString(SHA256.HashData(bytes));
        return  Task.CompletedTask;
    }

    private async Task SetHashedContentAsync(FileProcessingContext context)
    {
        if (context.IndexedPath is null)
        {
            context.HashedContent = await hashedContentRepository.GetHashedContentByHashAsync(context.ContentHash!);
            return;
        }
        context.HashedContent = await hashedContentRepository.GetByIdAsync(context.IndexedPath!.HashedContentId);
    }

    private async Task SetLinkedPathsAsync(FileProcessingContext context)
    {
        context.LinkedPaths =
            (await indexedPathRepository.GetPathsLinkedToContentAsync(context.HashedContent!.Id)).ToList();
    }
    
    // --- Add ---
    
    private async Task AddFilePathToDbAsync(FileProcessingContext context)
    {
        var pathData = IndexedPath.Create(context.FileData.FilePath, context.FileData.LastWriteTime,
            context.HashedContent!.Id);
        context.IndexedPath = await indexedPathRepository.CreateAsync(pathData);
    }
    
    private async Task AddHashedContentToDbAsync(FileProcessingContext context)
    {
        var hashedContent =  HashedContent.Create(context.ContentHash!);
        context.HashedContent = await hashedContentRepository.CreateAsync(hashedContent);
    }
    
    private async Task AddFileToIndexAsync(FileProcessingContext context)
    {
        try
        {
            var document = BuildDocument(context);
            context.Document = await esRepository.IndexFileAsync(document);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error indexing file {FilePath}", context.FileData.FilePath);
        }
    }

    private async Task AddPathToIndexAsync(FileProcessingContext context)
    {
        try
        {
            await esRepository.AddPathAsync(context.HashedContent!.Id.ToString(), context.FileData.FilePath);
            context.PathAddedToIndex = true;
            logger.LogDebug("ES AddPath succeeded for '{FilePath}'", context.FileData.FilePath);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "ES AddPath failed for '{FilePath}' on document {Id}",
                context.FileData.FilePath, context.HashedContent!.Id);
        }
    }
    
    // --- Update ---
    
    private async Task UpdateLastWriteTimeAsync(FileProcessingContext context)
    {
        var updatedPath = context.IndexedPath! with { LastWriteTime = context.FileData.LastWriteTime };
        context.IndexedPath = await indexedPathRepository.UpdateAsync(updatedPath);
    }

    private async Task UpdateHashedContentAsync(FileProcessingContext context)
    {
        var updated = context.HashedContent! with { ContentHash = context.ContentHash! };
        context.HashedContent = await hashedContentRepository.UpdateAsync(updated);
    }
    
    // --- Remove ---
    
    private async Task RemoveIndexedPathAsync(FileProcessingContext context)
    {
        await indexedPathRepository.DeleteAsync(context.IndexedPath!);
        context.IndexedPath = null;
    }
    
    private async Task<bool> RemovePathFromIndexAsync(string contentId, string path)
    {
        try
        {
            await esRepository.DeletePathAsync(contentId, path);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error removing file path {FilePath} from index", path);
            return false;
        }
    }
    
    // --- Rollback ---
    
    private async Task RollbackFullFileAsync(FileProcessingContext context)
    {
        if (context.IndexedPath is not null)
            await indexedPathRepository.DeleteAsync(context.IndexedPath);
        await hashedContentRepository.DeleteAsync(context.HashedContent!);
    }

    private async Task RollbackPathAsync(FileProcessingContext context)
    {
        await indexedPathRepository.DeleteAsync(context.IndexedPath!);
    }
    
    private async Task RollbackReindexAsync(HashedContent originalContent, IndexedPath originalPath)
    {
        await hashedContentRepository.UpdateAsync(originalContent);
        await indexedPathRepository.UpdateAsync(originalPath);
    }
    
    // --- Helpers ---
    
    public async Task<NotIndexedPath?> FileNotIndexedAsync(string filePath, NotIndexedPathType type, FailureReason reason)
    {
        try
        {
            var existing = await notIndexedPathRepository.GetByPathAsync(filePath);
            if (existing is not null)
                return existing;
            
            var pathData = NotIndexedPath.Create(filePath, type, reason);
            return await notIndexedPathRepository.CreateAsync(pathData);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing file {FileName}", filePath);
            return null;
        }
    }
    
    private FileDocument BuildDocument(FileProcessingContext context)
    {
        var id = context.HashedContent!.Id.ToString();
        var path = context.FileData.FilePath;

        if (context.IsBinary)
            return FileDocument.CreateBinary([path], Convert.ToBase64String(context.FileContentBytes!), id);

        return FileDocument.Create([path], context.FileContent!, id);
    }
}