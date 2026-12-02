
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
                cancellationToken);

            // Handle chatbot service failure.
            if (!result.Success)
            {
                return StatusCode(
                    StatusCodes.Status502BadGateway,
                    ApiResponse<ChatbotResponseDto>.Fail(
                        result.ErrorMessage ??
                        "Unable to process your message."));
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
