using System.Security.Claims;
using CourierParcelTrackingSystem.API.DTOs.Common;
using CourierParcelTrackingSystem.API.DTOs.Knowledge;
using CourierParcelTrackingSystem.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourierParcelTrackingSystem.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/KnowledgeDocument")]
public sealed class KnowledgeDocumentController : ControllerBase
{
    private readonly IKnowledgeDocumentService _service;
    private readonly IConfiguration _configuration;
    private readonly ILogger<KnowledgeDocumentController> _logger;

    public KnowledgeDocumentController(
        IKnowledgeDocumentService service,
        IConfiguration configuration,
        ILogger<KnowledgeDocumentController> logger)
    {
        _service = service;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(
        typeof(ApiResponse<KnowledgeDocumentResponseDto>),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        typeof(ApiResponse<KnowledgeDocumentResponseDto>),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
        typeof(ApiResponse<KnowledgeDocumentResponseDto>),
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<KnowledgeDocumentResponseDto>>> Upload(
        [FromForm(Name = "title")] string? title,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200)
        {
            return BadRequest(
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    "A document title of 1 to 200 characters is required."));
        }

        if (file is null || file.Length <= 0)
        {
            return BadRequest(
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    "A non-empty document file is required."));
        }

        var maximumFileSize = _configuration.GetValue<long?>(
            "KnowledgeDocuments:MaximumFileSizeBytes");
        if (!maximumFileSize.HasValue || maximumFileSize.Value <= 0)
        {
            _logger.LogError(
                "The maximum knowledge document file size is not configured correctly.");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    "Document upload is temporarily unavailable."));
        }

        if (file.Length > maximumFileSize.Value)
        {
            return BadRequest(
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    "The document exceeds the maximum allowed file size."));
        }

        if (!TryGetCurrentUserId(out var uploadedByUserId))
        {
            return Unauthorized(
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    "Invalid user information in token."));
        }

        try
        {
            var result = await _service.UploadDocumentAsync(
                new KnowledgeDocumentUploadRequestDto
                {
                    Title = title.Trim(),
                    File = file
                },
                uploadedByUserId,
                cancellationToken);

            var response = ApiResponse<KnowledgeDocumentResponseDto>.Ok(
                result,
                "Knowledge document uploaded and processed successfully.");
            return CreatedAtAction(
                nameof(GetDocumentById),
                new { id = result.DocumentId },
                response);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    exception.Message));
        }
        catch (InvalidDataException exception)
        {
            return BadRequest(
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    exception.Message));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Knowledge document upload failed for Admin user {UserId}.",
                uploadedByUserId);
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    "Document upload and processing could not be completed."));
        }
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(ApiResponse<IReadOnlyList<KnowledgeDocumentResponseDto>>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
        typeof(ApiResponse<IReadOnlyList<KnowledgeDocumentResponseDto>>),
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<KnowledgeDocumentResponseDto>>>>
        GetAllDocuments(CancellationToken cancellationToken)
    {
        try
        {
            var documents = await _service.GetAllDocumentsAsync(
                cancellationToken);
            return Ok(ApiResponse<IReadOnlyList<KnowledgeDocumentResponseDto>>.Ok(
                documents,
                "Knowledge documents retrieved successfully."));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Knowledge document listing failed.");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<IReadOnlyList<KnowledgeDocumentResponseDto>>.Fail(
                    "Knowledge documents could not be retrieved."));
        }
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(
        typeof(ApiResponse<KnowledgeDocumentResponseDto>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ApiResponse<KnowledgeDocumentResponseDto>),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ApiResponse<KnowledgeDocumentResponseDto>),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
        typeof(ApiResponse<KnowledgeDocumentResponseDto>),
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<KnowledgeDocumentResponseDto>>>
        GetDocumentById(
            int id,
            CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    "Document ID must be greater than zero."));
        }

        try
        {
            var document = await _service.GetDocumentByIdAsync(
                id,
                cancellationToken);
            return document is null
                ? NotFound(ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    "Knowledge document not found."))
                : Ok(ApiResponse<KnowledgeDocumentResponseDto>.Ok(
                    document,
                    "Knowledge document retrieved successfully."));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Knowledge document retrieval failed for {DocumentId}.",
                id);
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<KnowledgeDocumentResponseDto>.Fail(
                    "The knowledge document could not be retrieved."));
        }
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(
        typeof(ApiResponse<bool>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ApiResponse<bool>),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ApiResponse<bool>),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(
        typeof(ApiResponse<bool>),
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteDocument(
        int id,
        CancellationToken cancellationToken)
    {
        if (id <= 0)
        {
            return BadRequest(
                ApiResponse<bool>.Fail(
                    "Document ID must be greater than zero."));
        }

        try
        {
            var deleted = await _service.DeleteDocumentAsync(
                id,
                cancellationToken);
            return !deleted
                ? NotFound(ApiResponse<bool>.Fail(
                    "Knowledge document not found."))
                : Ok(ApiResponse<bool>.Ok(
                    true,
                    "Knowledge document deleted successfully."));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Knowledge document deletion failed for {DocumentId}.",
                id);
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse<bool>.Fail(
                    "Document deletion could not be completed. Retrying is safe."));
        }
    }

    private bool TryGetCurrentUserId(out int userId)
    {
        return int.TryParse(
                   User.FindFirstValue(ClaimTypes.NameIdentifier),
                   out userId) &&
               userId > 0;
    }
}
