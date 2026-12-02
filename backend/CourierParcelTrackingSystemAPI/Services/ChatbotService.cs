using CourierParcelTrackingSystem.API.DTOs.Chatbot;
using CourierParcelTrackingSystem.API.Entities;
using CourierParcelTrackingSystem.API.Repositories.Interfaces;
using CourierParcelTrackingSystem.API.Services.Interfaces;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CourierParcelTrackingSystem.API.Services.Implementations;

public class ChatbotService : IChatbotService
{
    private readonly IAiPromptRepository _promptRepository;
    private readonly IAiRequestRepository _requestRepository;
    private readonly IAiModelRepository _modelRepository;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public ChatbotService(
        IAiPromptRepository promptRepository,
        IAiRequestRepository requestRepository,
        IAiModelRepository modelRepository,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _promptRepository = promptRepository;
        _requestRepository = requestRepository;
        _modelRepository = modelRepository;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
    }

    public async Task<ChatbotResponseDto> SendMessageAsync(
        int userId,
        string message,
        CancellationToken cancellationToken = default)
    {
        AiRequest? aiRequest = null;

        try
        {
            // Get the active chatbot prompt from SQL Server.
            var prompt = await _promptRepository.GetActivePromptAsync(
                "COURIER_CHATBOT", cancellationToken);

            if (prompt == null)
            {
                throw new InvalidOperationException(
                    "Active chatbot prompt was not found.");
            }

            // Get the active Groq model from SQL Server.
            var model = await _modelRepository.GetActiveGroqModelAsync(
                cancellationToken);

            if (model == null)
            {
                throw new InvalidOperationException(
                    "Active Groq model was not found.");
            }

            // Read API key securely from application configuration.
            var apiKey = _configuration["Groq:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "Groq API key is not configured.");
            }

            var baseUrl = model.AiProvider.BaseUrl?.TrimEnd('/');

            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new InvalidOperationException(
                    "Groq provider BaseUrl is not configured.");
            }

            // Store the user message as valid JSON.
            aiRequest = new AiRequest
            {
                AiPromptId = prompt.AiPromptId,
                AiModelId = model.AiModelId,
                RequestedBy = userId,
                RequestPurpose = "CHATBOT",
                InputSnapshot = JsonSerializer.Serialize(new
                {
                    Message = message
                }),
                RequestStatus = "Pending",
                RequestedAt = DateTime.UtcNow
            };

            await _requestRepository.AddAsync(aiRequest, cancellationToken);
            await _requestRepository.SaveChangesAsync(cancellationToken);

            // Prepare Groq API request.
            var requestBody = new
            {
                model = model.ModelCode,
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = prompt.PromptText
                    },
                    new
                    {
                        role = "user",
                        content = message
                    }
                },
                temperature = 0.7,
                max_completion_tokens = 500
            };

            var client = _httpClientFactory.CreateClient();

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{baseUrl}/chat/completions");

            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);

            request.Content = new StringContent(
                JsonSerializer.Serialize(requestBody),
                Encoding.UTF8,
                "application/json");

            using var response = await client.SendAsync(
                request, cancellationToken);

            var responseContent = await response.Content.ReadAsStringAsync(
                cancellationToken);

            response.EnsureSuccessStatusCode();

            using var jsonDocument = JsonDocument.Parse(responseContent);

            var reply = jsonDocument.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            if (string.IsNullOrWhiteSpace(reply))
            {
                throw new InvalidOperationException(
                    "Groq returned an empty response.");
            }

            // Store the AI response as valid JSON.
            aiRequest.OutputSnapshot = JsonSerializer.Serialize(new
            {
                Reply = reply
            });

            aiRequest.RequestStatus = "Succeeded";
            aiRequest.CompletedAt = DateTime.UtcNow;

            await _requestRepository.SaveChangesAsync(cancellationToken);

            return new ChatbotResponseDto
            {
                Reply = reply,
                Success = true
            };
        }
        catch (Exception ex)
        {
            // Record failed requests without exposing internal errors.
            if (aiRequest != null)
            {
                aiRequest.RequestStatus = "Failed";
                aiRequest.ErrorMessage = ex.Message.Length > 2000
                    ? ex.Message[..2000]
                    : ex.Message;

                aiRequest.CompletedAt = DateTime.UtcNow;

                try
                {
                    await _requestRepository.SaveChangesAsync(
                        cancellationToken);
                }
                catch
                {
                    // Preserve the original chatbot error.
                }
            }

            return new ChatbotResponseDto
            {
                Reply = string.Empty,
                Success = false,
                ErrorMessage = "Unable to process your message right now."
            };
        }
    }
}