using System.Buffers;
using CourierParcelTrackingSystem.API.DTOs.Knowledge;
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using CourierParcelTrackingSystem.API.Services.Interfaces;

namespace CourierParcelTrackingSystem.API.Services;

public class KnowledgeDocumentService : IKnowledgeDocumentService
{
    private static readonly HashSet<string> SupportedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf",
            ".docx",
            ".txt"
        };

    private readonly IKnowledgeDocumentRepository _repository;
    private readonly IDocumentExtractionService _documentExtractionService;
    private readonly ITextChunkingService _textChunkingService;
    private readonly IGeminiEmbeddingService _geminiEmbeddingService;
    private readonly IQdrantKnowledgeService _qdrantKnowledgeService;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<KnowledgeDocumentService> _logger;

    public KnowledgeDocumentService(
        IKnowledgeDocumentRepository repository,
        IDocumentExtractionService documentExtractionService,
        ITextChunkingService textChunkingService,
        IGeminiEmbeddingService geminiEmbeddingService,
        IQdrantKnowledgeService qdrantKnowledgeService,
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<KnowledgeDocumentService> logger)
    {
        _repository = repository;
        _documentExtractionService = documentExtractionService;
        _textChunkingService = textChunkingService;
        _geminiEmbeddingService = geminiEmbeddingService;
        _qdrantKnowledgeService = qdrantKnowledgeService;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task<KnowledgeDocumentResponseDto> UploadDocumentAsync(
        KnowledgeDocumentUploadRequestDto request,
        int uploadedByUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (uploadedByUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(uploadedByUserId),
                "Uploader user ID must be greater than zero.");
        }

        var title = request.Title?.Trim();
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200)
        {
            throw new ArgumentException(
                "A document title of 1 to 200 characters is required.",
                nameof(request));
        }

        var file = request.File;
        if (file is null)
        {
            throw new ArgumentException(
                "A document file is required.",
                nameof(request));
        }

        var originalFileName = Path.GetFileName(file.FileName)?.Trim();
        var extension = Path.GetExtension(originalFileName)?.ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(originalFileName) ||
            originalFileName.Length > 255 ||
            string.IsNullOrWhiteSpace(extension) ||
            !SupportedExtensions.Contains(extension))
        {
            throw new InvalidDataException(
                "Only PDF, DOCX, and TXT documents with a valid filename are supported.");
        }

        var maximumFileSize = _configuration.GetValue<long?>(
            "KnowledgeDocuments:MaximumFileSizeBytes");
        if (!maximumFileSize.HasValue || maximumFileSize.Value <= 0)
        {
            throw new InvalidOperationException(
                "The maximum knowledge document file size is not configured correctly.");
        }

        if (file.Length <= 0 || file.Length > maximumFileSize.Value)
        {
            throw new InvalidDataException(
                "The document is empty or exceeds the maximum allowed file size.");
        }

        string? storedFilePath = null;
        KnowledgeDocument? document = null;

        try
        {
            var storageRoot = GetPrivateStorageRoot();
            Directory.CreateDirectory(storageRoot);

            var storedFileName = $"{Guid.NewGuid():N}{extension}";
            storedFilePath = GetPathUnderStorageRoot(
                storageRoot,
                storedFileName);
            EnsureOutsideWebRoot(storedFilePath);

            var fileSizeBytes = await StoreUploadedFileAsync(
                file,
                storedFilePath,
                maximumFileSize.Value,
                cancellationToken);

            string extractedText;
            await using (var documentStream = new FileStream(
                             storedFilePath,
                             FileMode.Open,
                             FileAccess.Read,
                             FileShare.Read,
                             bufferSize: 81920,
                             FileOptions.Asynchronous | FileOptions.SequentialScan))
            {
                extractedText = await _documentExtractionService.ExtractTextAsync(
                    documentStream,
                    extension,
                    cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(extractedText) ||
                !extractedText.Any(char.IsLetterOrDigit))
            {
                throw new InvalidDataException(
                    "The document contains no meaningful readable text.");
            }

            var chunks = _textChunkingService.Chunk(extractedText);
            if (chunks.Count == 0)
            {
                throw new InvalidDataException(
                    "The document contains no text that can be indexed.");
            }

            var embeddings = new List<float[]>(chunks.Count);
            foreach (var chunk in chunks)
            {
                cancellationToken.ThrowIfCancellationRequested();
                embeddings.Add(
                    await _geminiEmbeddingService.GenerateDocumentEmbeddingAsync(
                        title,
                        chunk.Text,
                        cancellationToken));
            }

            document = new KnowledgeDocument
            {
                Title = title,
                OriginalFileName = originalFileName,
                StoredFileName = storedFileName,
                FileExtension = extension,
                FileSizeBytes = fileSizeBytes,
                StoragePath = storedFilePath,
                UploadedByUserId = uploadedByUserId,
                CreatedAt = DateTime.UtcNow,
                IsActive = false,
                IsDeleted = false
            };

            document = await _repository.AddAsync(
                document,
                cancellationToken);
            if (document.DocumentId <= 0)
            {
                throw new InvalidOperationException(
                    "The document metadata record was not created.");
            }

            await _qdrantKnowledgeService.StoreDocumentChunksAsync(
                document.DocumentId,
                document.Title,
                document.OriginalFileName,
                chunks,
                embeddings,
                cancellationToken);

            document.IsActive = true;
            document.UpdatedAt = DateTime.UtcNow;
            await _repository.UpdateAsync(document, cancellationToken);

            return Map(document);
        }
        catch (OperationCanceledException exception)
        {
            _logger.LogWarning(
                exception,
                "Knowledge document upload was cancelled for uploader {UploaderUserId}.",
                uploadedByUserId);
            await CompensateFailedUploadAsync(
                document,
                storedFilePath,
                cancellationToken: CancellationToken.None);
            throw;
        }
        catch (InvalidDataException exception)
        {
            _logger.LogWarning(
                exception,
                "Knowledge document upload was rejected for uploader {UploaderUserId}.",
                uploadedByUserId);
            await CompensateFailedUploadAsync(
                document,
                storedFilePath,
                cancellationToken: CancellationToken.None);
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Knowledge document processing failed for uploader {UploaderUserId}.",
                uploadedByUserId);
            await CompensateFailedUploadAsync(
                document,
                storedFilePath,
                cancellationToken: CancellationToken.None);
            throw new InvalidOperationException(
                "Document upload and processing could not be completed.");
        }
    }

    public async Task<IReadOnlyList<KnowledgeDocumentResponseDto>> GetAllDocumentsAsync(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var documents = await _repository.GetAllAsync(cancellationToken);
            return documents.Select(Map).ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Failed to retrieve knowledge documents.");
            throw new InvalidOperationException(
                "Knowledge documents could not be retrieved.");
        }
    }

    public async Task<KnowledgeDocumentResponseDto?> GetDocumentByIdAsync(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        if (documentId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(documentId),
                "Document ID must be greater than zero.");
        }

        try
        {
            var document = await _repository.GetByIdAsync(
                documentId,
                cancellationToken);
            return document is null ? null : Map(document);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to retrieve knowledge document {DocumentId}.",
                documentId);
            throw new InvalidOperationException(
                "The knowledge document could not be retrieved.");
        }
    }

    public async Task<bool> DeleteDocumentAsync(
        int documentId,
        CancellationToken cancellationToken = default)
    {
        if (documentId <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(documentId),
                "Document ID must be greater than zero.");
        }

        KnowledgeDocument? document;
        try
        {
            document = await _repository.GetByIdForDeletionAsync(
                documentId,
                cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to locate knowledge document {DocumentId} for deletion.",
                documentId);
            throw new InvalidOperationException(
                "The knowledge document could not be deleted.");
        }

        if (document is null)
        {
            return false;
        }

        try
        {
            await _qdrantKnowledgeService.DeleteDocumentVectorsAsync(
                documentId,
                cancellationToken);

            if (!document.IsDeleted &&
                !await _repository.SoftDeleteAsync(
                    documentId,
                    cancellationToken))
            {
                var latestDocument =
                    await _repository.GetByIdForDeletionAsync(
                        documentId,
                        cancellationToken);
                if (latestDocument is null)
                {
                    return false;
                }

                if (!latestDocument.IsDeleted)
                {
                    throw new InvalidOperationException(
                        "The document could not be marked as deleted.");
                }

                document = latestDocument;
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Failed to remove knowledge document {DocumentId}; retry is safe.",
                documentId);
            throw new InvalidOperationException(
                "Document deletion could not be completed. Retrying is safe.");
        }

        try
        {
            var storedFilePath = GetStoredDocumentPath(document);
            File.Delete(storedFilePath);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Knowledge document {DocumentId} is inactive but its private file could not be removed.",
                documentId);
            throw new InvalidOperationException(
                "The document was removed from active use, but private file cleanup failed.");
        }

        return true;
    }

    private async Task<long> StoreUploadedFileAsync(
        IFormFile file,
        string destinationPath,
        long maximumFileSize,
        CancellationToken cancellationToken)
    {
        await using var source = file.OpenReadStream();
        await using var destination = new FileStream(
            destinationPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        var buffer = ArrayPool<byte>.Shared.Rent(81920);
        long totalBytes = 0;
        try
        {
            int bytesRead;
            while ((bytesRead = await source.ReadAsync(
                       buffer.AsMemory(0, buffer.Length),
                       cancellationToken)) > 0)
            {
                if (totalBytes > maximumFileSize - bytesRead)
                {
                    throw new InvalidDataException(
                        "The document exceeds the maximum allowed file size.");
                }

                await destination.WriteAsync(
                    buffer.AsMemory(0, bytesRead),
                    cancellationToken);
                totalBytes += bytesRead;
            }

            if (totalBytes == 0)
            {
                throw new InvalidDataException(
                    "The uploaded document is empty.");
            }

            await destination.FlushAsync(cancellationToken);
            return totalBytes;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private async Task CompensateFailedUploadAsync(
        KnowledgeDocument? document,
        string? storedFilePath,
        CancellationToken cancellationToken)
    {
        var metadataIsSafelyRemoved =
            document is null || document.DocumentId <= 0;
        if (document is not null && document.DocumentId > 0)
        {
            document.IsActive = false;
            document.IsDeleted = false;
            document.UpdatedAt = DateTime.UtcNow;

            try
            {
                await _repository.UpdateAsync(document, cancellationToken);
            }
            catch (Exception cleanupException)
            {
                _logger.LogError(
                    cleanupException,
                    "Could not mark failed knowledge document {DocumentId} inactive.",
                    document.DocumentId);
            }

            var vectorsRemoved = false;
            try
            {
                await _qdrantKnowledgeService.DeleteDocumentVectorsAsync(
                    document.DocumentId,
                    cancellationToken);
                vectorsRemoved = true;
            }
            catch (Exception cleanupException)
            {
                _logger.LogError(
                    cleanupException,
                    "Could not remove partial vectors for failed knowledge document {DocumentId}.",
                    document.DocumentId);
            }

            if (vectorsRemoved)
            {
                document.IsActive = false;
                document.IsDeleted = true;
                document.UpdatedAt = DateTime.UtcNow;

                try
                {
                    await _repository.UpdateAsync(document, cancellationToken);
                    metadataIsSafelyRemoved = true;
                }
                catch (Exception cleanupException)
                {
                    _logger.LogError(
                        cleanupException,
                        "Could not soft-delete failed knowledge document {DocumentId}.",
                        document.DocumentId);
                }
            }
        }

        if (metadataIsSafelyRemoved &&
            !string.IsNullOrWhiteSpace(storedFilePath))
        {
            try
            {
                File.Delete(storedFilePath);
            }
            catch (Exception cleanupException)
            {
                _logger.LogError(
                    cleanupException,
                    "Could not remove temporary knowledge document file.");
            }
        }
    }

    private string GetPrivateStorageRoot()
    {
        var configuredPath = _configuration[
            "KnowledgeDocuments:StoragePath"];
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            throw new InvalidOperationException(
                "Private knowledge document storage is not configured.");
        }

        var storageRoot = Path.GetFullPath(
            configuredPath,
            _environment.ContentRootPath);
        EnsureOutsideWebRoot(storageRoot);
        return storageRoot;
    }

    private string GetPathUnderStorageRoot(
        string storageRoot,
        string storedFileName)
    {
        var path = Path.GetFullPath(
            Path.Combine(storageRoot, storedFileName));
        var relativePath = Path.GetRelativePath(storageRoot, path);
        if (relativePath == "." ||
            Path.IsPathRooted(relativePath) ||
            relativePath == ".." ||
            relativePath.StartsWith(
                $"..{Path.DirectorySeparatorChar}",
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The generated document path is outside private storage.");
        }

        return path;
    }

    private string GetStoredDocumentPath(KnowledgeDocument document)
    {
        var path = Path.GetFullPath(document.StoragePath);
        if (!string.Equals(
                Path.GetFileName(path),
                document.StoredFileName,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The stored document path is invalid.");
        }

        EnsureOutsideWebRoot(path);
        return path;
    }

    private void EnsureOutsideWebRoot(string path)
    {
        var webRoot = Path.GetFullPath(
            _environment.WebRootPath ??
            Path.Combine(_environment.ContentRootPath, "wwwroot"));
        var fullPath = Path.GetFullPath(path);
        var relativePath = Path.GetRelativePath(webRoot, fullPath);

        if (relativePath == "." ||
            (!Path.IsPathRooted(relativePath) &&
             relativePath != ".." &&
             !relativePath.StartsWith(
                 $"..{Path.DirectorySeparatorChar}",
                 StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                "Knowledge document storage must be outside the web root.");
        }
    }

    private static KnowledgeDocumentResponseDto Map(
        KnowledgeDocument document) =>
        new()
        {
            DocumentId = document.DocumentId,
            Title = document.Title,
            OriginalFileName = document.OriginalFileName,
            FileSizeBytes = document.FileSizeBytes,
            ProcessingStatus = "Processed",
            CreatedAt = document.CreatedAt
        };
}
