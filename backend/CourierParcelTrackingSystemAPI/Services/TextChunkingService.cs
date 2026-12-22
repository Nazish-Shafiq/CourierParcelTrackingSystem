using System.Text;
using System.Text.RegularExpressions;
using CourierParcelTrackingSystem.API.DTOs.Knowledge;
using CourierParcelTrackingSystem.API.Services.Interfaces;

namespace CourierParcelTrackingSystem.API.Services;

public class TextChunkingService : ITextChunkingService
{
    private const int DefaultChunkSize = 1000;
    private const int DefaultOverlap = 150;
    private readonly IConfiguration _configuration;

    public TextChunkingService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IReadOnlyList<TextChunkDto> Chunk(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<TextChunkDto>();
        }

        var chunkSize = _configuration.GetValue(
            "KnowledgeDocuments:ChunkSize",
            DefaultChunkSize);
        var overlap = _configuration.GetValue(
            "KnowledgeDocuments:ChunkOverlap",
            DefaultOverlap);

        if (chunkSize < 100)
        {
            throw new InvalidOperationException(
                "The configured text chunk size is too small.");
        }

        if (overlap < 0 || overlap >= chunkSize)
        {
            throw new InvalidOperationException(
                "The configured text chunk overlap is invalid.");
        }

        var normalizedText = NormalizeText(text);
        if (normalizedText.Length == 0)
        {
            return Array.Empty<TextChunkDto>();
        }

        var chunks = new List<TextChunkDto>();
        var start = 0;
        var chunkIndex = 0;

        while (start < normalizedText.Length)
        {
            var remaining = normalizedText.Length - start;
            var end = remaining <= chunkSize
                ? normalizedText.Length
                : FindChunkEnd(normalizedText, start, chunkSize);

            var chunkText = normalizedText[start..end].Trim();
            if (!string.IsNullOrWhiteSpace(chunkText))
            {
                chunks.Add(new TextChunkDto(chunkIndex++, chunkText));
            }

            if (end >= normalizedText.Length)
            {
                break;
            }

            start = Math.Max(end - overlap, start + 1);
        }

        return chunks;
    }

    private static int FindChunkEnd(
        string text,
        int start,
        int chunkSize)
    {
        var maximumEnd = Math.Min(start + chunkSize, text.Length);
        if (maximumEnd >= text.Length)
        {
            return text.Length;
        }

        var whitespace = text.LastIndexOfAny(
            [' ', '\t', '\r', '\n'],
            maximumEnd - 1,
            maximumEnd - start);

        return whitespace >= start
            ? whitespace + 1
            : maximumEnd;
    }

    private static string NormalizeText(string text)
    {
        var normalized = Regex.Replace(
            text,
            @"\r\n?",
            "\n",
            RegexOptions.CultureInvariant);

        normalized = Regex.Replace(
            normalized,
            @"[^\S\r\n]+",
            " ",
            RegexOptions.CultureInvariant);

        return Regex.Replace(
            normalized,
            @"\n{3,}",
            "\n\n",
            RegexOptions.CultureInvariant).Trim();
    }
}
