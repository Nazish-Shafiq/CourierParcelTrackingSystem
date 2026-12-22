
using System.Security.Claims;
using CourierParcelTrackingSystem.API.DTOs.Chatbot;
using CourierParcelTrackingSystem.API.DTOs.Common;
using CourierParcelTrackingSystem.API.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CourierParcelTrackingSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatbotController : ControllerBase
{
    private readonly IChatbotService _chatbotService;

    public ChatbotController(IChatbotService chatbotService)
    {
        _chatbotService = chatbotService;
    }

    // Send a message to the AI chatbot.
    [HttpPost("message")]
    [ProducesResponseType(typeof(ApiResponse<ChatbotResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<ChatbotResponseDto>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<ChatbotResponseDto>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<ChatbotResponseDto>), StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> SendMessage(
        [FromBody] ChatbotRequestDto request,
        CancellationToken cancellationToken)
    {
        // Validate the incoming message.
        if (request == null ||
            string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(
                ApiResponse<ChatbotResponseDto>.Fail(
                    "Please enter a message."));
        }

        try
        {
            // Get the logged-in user's ID from JWT claims.
            int userId = CurrentUserId();

            // Send the message to the chatbot service.
            var result = await _chatbotService.SendMessageAsync(
                userId,
                request.Message.Trim(),
                request.ConversationId,
                User,
                cancellationToken);

            // Handle chatbot service failure.
            if (!result.Success)
            {
                var errorMessage = result.ErrorMessage ??
                    "Unable to process your message.";

                return result.ErrorCode switch
                {
                    "invalid_message" => BadRequest(
                        ApiResponse<ChatbotResponseDto>.Fail(errorMessage)),
                    "conversation_not_found" => NotFound(
                        ApiResponse<ChatbotResponseDto>.Fail(errorMessage)),
                    _ => StatusCode(
                        StatusCodes.Status502BadGateway,
                        new ApiResponse<ChatbotResponseDto>
                        {
                            Success = false,
                            Message = errorMessage,
                            Data = result
                        })
                };
            }

            // Return the successful AI response.
            return Ok(
                ApiResponse<ChatbotResponseDto>.Ok(
                    result,
                    "Chatbot response generated successfully."));
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(
                ApiResponse<ChatbotResponseDto>.Fail(
                    "User authentication failed."));
        }
    }

    /// <summary>Lists conversations owned by the authenticated user.</summary>
    [HttpGet("conversations")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ChatConversationResponseDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetConversations(
        CancellationToken cancellationToken)
    {
        try
        {
            var conversations = await _chatbotService.GetConversationsAsync(
                CurrentUserId(),
                cancellationToken);

            return Ok(ApiResponse<IReadOnlyList<ChatConversationResponseDto>>.Ok(
                conversations,
                "Conversations retrieved successfully."));
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(
                ApiResponse<IReadOnlyList<ChatConversationResponseDto>>.Fail(
                    "User authentication failed."));
        }
    }

    /// <summary>Returns the messages for a conversation owned by the authenticated user.</summary>
    [HttpGet("conversations/{conversationId:int}/messages")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ChatMessageResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<ChatMessageResponseDto>>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetConversationMessages(
        int conversationId,
        CancellationToken cancellationToken)
    {
        try
        {
            var messages = await _chatbotService.GetConversationMessagesAsync(
                CurrentUserId(),
                conversationId,
                cancellationToken);

            if (messages == null)
            {
                return NotFound(
                    ApiResponse<IReadOnlyList<ChatMessageResponseDto>>.Fail(
                        "Conversation not found."));
            }

            return Ok(ApiResponse<IReadOnlyList<ChatMessageResponseDto>>.Ok(
                messages,
                "Conversation messages retrieved successfully."));
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(
                ApiResponse<IReadOnlyList<ChatMessageResponseDto>>.Fail(
                    "User authentication failed."));
        }
    }

    /// <summary>Soft-deletes a conversation owned by the authenticated user.</summary>
    [HttpDelete("conversations/{conversationId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteConversation(
        int conversationId,
        CancellationToken cancellationToken)
    {
        try
        {
            var deleted = await _chatbotService.DeleteConversationAsync(
                CurrentUserId(),
                conversationId,
                cancellationToken);

            if (!deleted)
            {
                return NotFound(
                    ApiResponse<object>.Fail("Conversation not found."));
            }

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Unauthorized(ApiResponse<object>.Fail(
                "User authentication failed."));
        }
    }

    // Extract the authenticated user's ID from JWT claims.
    private int CurrentUserId()
    {
        var value = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (!int.TryParse(value, out var id))
        {
            throw new UnauthorizedAccessException();
        }

        return id;
    }
}
