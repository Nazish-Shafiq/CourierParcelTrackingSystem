namespace CourierParcelTrackingSystem.API.DTOs.ParcelTracking;

public sealed class ParcelTrackingToolDataDto
{
    public string TrackingNumber { get; set; } = string.Empty;

    public DateTime BookingDate { get; set; }

    public DateTime? ExpectedDeliveryDate { get; set; }

    public DateTime? DeliveredAt { get; set; }

    public decimal TotalWeightKg { get; set; }

    public string CurrentStatusName { get; set; } = string.Empty;

    public string CurrentStatusCode { get; set; } = string.Empty;

    public string? RouteName { get; set; }

    public string? OriginHubName { get; set; }

    public string? DestinationHubName { get; set; }

    public string? CurrentHubName { get; set; }

    public DateTime? LastStatusEventAt { get; set; }

    public IReadOnlyList<ParcelTrackingToolEventDto> StatusEvents { get; set; } =
        Array.Empty<ParcelTrackingToolEventDto>();
}

public sealed class ParcelTrackingToolEventDto
{
    public string StatusName { get; set; } = string.Empty;

    public string StatusCode { get; set; } = string.Empty;

    public DateTime EventAt { get; set; }

    public string? HubName { get; set; }
}
