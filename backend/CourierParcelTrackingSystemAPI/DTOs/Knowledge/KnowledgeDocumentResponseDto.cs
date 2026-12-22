namespace CourierParcelTrackingSystem.API.DTOs.Knowledge;

public class KnowledgeDocumentResponseDto
{
    public int DocumentId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string ProcessingStatus { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
