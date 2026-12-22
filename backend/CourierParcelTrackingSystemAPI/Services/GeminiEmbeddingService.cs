
﻿using System.Net.Http.Json;
using System.Text.Json;
using CourierParcelTrackingSystem.API.Services.Interfaces;

namespace CourierParcelTrackingSystem.API.Services;

public class GeminiEmbeddingService : IGeminiEmbeddingService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private const int RequiredDimensions = 768;
    private const string SupportedModel = "gemini-embedding-2";

    private const string ApiUrl =
        "https://generativelanguage.googleapis.com/v1beta/models/";

    public GeminiEmbeddingService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public Task<float[]> GenerateDocumentEmbeddingAsync(
        string title,
        string text,
        CancellationToken cancellationToken = default)
    {
        // Prefix helps Gemini understand that this is document content.
        string input = $"title: {title} | text: {text}";

        return GenerateEmbeddingAsync(input, cancellationToken);
    }

    public Task<float[]> GenerateQueryEmbeddingAsync(
        string query,
        CancellationToken cancellationToken = default)
    {
        // Prefix identifies the input as a search query.
        string input = $"task: search result | query: {query}";

        return GenerateEmbeddingAsync(input, cancellationToken);
    }

    private async Task<float[]> GenerateEmbeddingAsync(
        string input,
        CancellationToken cancellationToken)
    {
        var apiKey = _configuration["Gemini:ApiKey"]?.Trim();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException(
                "Gemini API key is not configured.");
        }

        var model = _configuration["Gemini:Model"]?.Trim();
        if (string.IsNullOrWhiteSpace(model))
        {
            throw new InvalidOperationException(
                "Gemini embedding model is not configured.");
        }

        if (!string.Equals(model, SupportedModel, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The configured Gemini embedding model is not supported.");
        }

        var dimensions = _configuration.GetValue<int>(
            "Gemini:OutputDimensionality");
        if (dimensions != RequiredDimensions)
        {
            throw new InvalidOperationException(
                "Gemini embeddings must be configured for 768 dimensions.");
        }

        string url = $"{ApiUrl}{model}:embedContent";

        using var request = new HttpRequestMessage(
            HttpMethod.Post, url);

        request.Headers.Add("x-goog-api-key", apiKey);

        // Request a 768-dimensional embedding.
        request.Content = JsonContent.Create(new
        {
            content = new
            {
                parts = new[]
                {
                    new { text = input }
                }
            },
            output_dimensionality = dimensions
        });

        using var response = await _httpClient.SendAsync(
            request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Gemini embedding API failed with HTTP status {(int)response.StatusCode}.",
                null,
                response.StatusCode);
        }

        float[] embedding;
        try
        {
            await using var responseStream =
                await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(
                responseStream,
                cancellationToken: cancellationToken);

            if (!document.RootElement.TryGetProperty("embedding", out var embeddingElement) ||
                embeddingElement.ValueKind != JsonValueKind.Object ||
                !embeddingElement.TryGetProperty("values", out var values) ||
                values.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException(
                    "Gemini returned a malformed embedding response.");
            }

            embedding = values
                .EnumerateArray()
                .Select(value => value.GetSingle())
                .ToArray();
        }
        catch (JsonException)
        {
            throw new InvalidOperationException(
                "Gemini returned a malformed embedding response.");
        }

        if (embedding.Length != dimensions)
        {
            throw new InvalidOperationException(
                $"Expected {dimensions} dimensions, " +
                $"but Gemini returned {embedding.Length}.");
        }

        return embedding;
    }
}
