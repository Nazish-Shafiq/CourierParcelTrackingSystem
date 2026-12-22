using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace CourierParcelTrackingSystem.API.DTOs.Knowledge;

public class KnowledgeDocumentUploadRequestDto
{
    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public IFormFile? File { get; set; }
}
