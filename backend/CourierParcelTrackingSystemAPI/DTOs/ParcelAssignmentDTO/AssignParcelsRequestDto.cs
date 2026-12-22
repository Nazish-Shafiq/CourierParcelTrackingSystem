namespace CourierParcelTrackingSystem.API.DTOs.ParcelAssignmentDTO;

public class AssignParcelsRequestDto
{
    public List<long> ParcelIds { get; set; } = new();

    public int CourierId { get; set; }

    public string? AssignmentNotes { get; set; }
}
