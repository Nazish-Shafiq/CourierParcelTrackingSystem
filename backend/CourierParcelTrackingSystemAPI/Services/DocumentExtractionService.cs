using System.Text;
using System.Text.RegularExpressions;
using CourierParcelTrackingSystem.API.Services.Interfaces;
using DocumentFormat.OpenXml.Packaging;
using UglyToad.PdfPig;

namespace CourierParcelTrackingSystem.API.Services;

public class DocumentExtractionService : IDocumentExtractionService
{
    private const long DefaultMaximumFileSizeBytes = 25 * 1024 * 1024;
    private readonly IConfiguration _configuration;

    public DocumentExtractionService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<string> ExtractTextAsync(
        Stream inputStream,
        string fileExtension,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(inputStream);

        var normalizedExtension = NormalizeExtension(fileExtension);
        if (normalizedExtension is not ".pdf" and not ".docx" and not ".txt")
        {
            throw new ArgumentException(
                "Only PDF, DOCX, and TXT files are supported.",
                nameof(fileExtension));
        }

        var maximumSize = _configuration.GetValue<long?>(
            "KnowledgeDocuments:MaximumFileSizeBytes")
            ?? DefaultMaximumFileSizeBytes;

        if (maximumSize <= 0)
        {
            throw new InvalidOperationException(
                "The document maximum file size is not configured correctly.");
        }

        if (inputStream.CanSeek && inputStream.Length > maximumSize)
        {
            throw new InvalidDataException(
                "The document exceeds the maximum allowed file size.");
        }

        if (!inputStream.CanRead)
        {
            throw new ArgumentException(
                "The document stream is not readable.",
                nameof(inputStream));
        }

        string text = normalizedExtension switch
        {
            ".pdf" => ExtractPdfText(inputStream, cancellationToken),
            ".docx" => ExtractDocxText(inputStream, cancellationToken),
            ".txt" => await ExtractTxtTextAsync(
                inputStream,
                cancellationToken),
            _ => string.Empty
        };

        text = NormalizeExtractedText(text);
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidDataException(
                "The document contains no readable text.");
        }

        return text;
    }

    private static string ExtractPdfText(
        Stream inputStream,
        CancellationToken cancellationToken)
    {
        try
        {
            using var document = PdfDocument.Open(inputStream);
            var pages = new StringBuilder();

            foreach (var page in document.GetPages())
            {
                cancellationToken.ThrowIfCancellationRequested();
                pages.AppendLine(page.Text);
            }

            return pages.ToString();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is not OutOfMemoryException &&
            exception is not StackOverflowException)
        {
            throw new InvalidDataException(
                "The PDF is malformed or unreadable.",
                exception);
        }
    }

    private static string ExtractDocxText(
        Stream inputStream,
        CancellationToken cancellationToken)
    {
        try
        {
            using var document = WordprocessingDocument.Open(
                inputStream,
                false);
            var body = document.MainDocumentPart?.Document?.Body;
            if (body == null)
            {
                return string.Empty;
            }

            var text = new StringBuilder();
            foreach (var paragraph in body.Descendants<
                         DocumentFormat.OpenXml.Wordprocessing.Paragraph>())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var paragraphText = paragraph.InnerText;
                if (!string.IsNullOrWhiteSpace(paragraphText))
                {
                    text.AppendLine(paragraphText.Trim());
                }
            }

            return text.ToString();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (
            exception is not OutOfMemoryException &&
            exception is not StackOverflowException)
        {
            throw new InvalidDataException(
                "The DOCX is malformed or unreadable.",
                exception);
        }
    }

    private static async Task<string> ExtractTxtTextAsync(
        Stream inputStream,
        CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(
            inputStream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            leaveOpen: true);

        var text = await reader.ReadToEndAsync(cancellationToken);
        return text;
    }

    private static string NormalizeExtension(string fileExtension)
    {
        var normalized = fileExtension?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        return normalized.StartsWith('.')
            ? normalized.ToLowerInvariant()
            : $".{normalized.ToLowerInvariant()}";
    }

    private static string NormalizeExtractedText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        return Regex.Replace(
            text,
            @"[ \t]+\r?\n",
            "\n",
            RegexOptions.CultureInvariant)
            .Trim();
    }
}
