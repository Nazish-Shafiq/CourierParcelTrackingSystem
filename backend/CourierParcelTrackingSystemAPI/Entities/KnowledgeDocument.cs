
namespace CourierParcelTrackingSystem.API.Entities;

public partial class KnowledgeDocument
{
    public int DocumentId { get; set; }

    public string Title { get; set; } = null!;

    public string OriginalFileName { get; set; } = null!;

    public string StoredFileName { get; set; } = null!;

    public string FileExtension { get; set; } = null!;

    public long FileSizeBytes { get; set; }

    public string StoragePath { get; set; } = null!;

    public int UploadedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public bool IsActive { get; set; }

    public bool IsDeleted { get; set; }

    // Navigation property
    public virtual User UploadedByUser { get; set; } = null!;
}
