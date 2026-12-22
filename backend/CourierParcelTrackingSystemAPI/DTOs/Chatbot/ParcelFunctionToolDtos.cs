using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CourierParcelTrackingSystem.API.DTOs.Chatbot;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ParcelFunctionToolRequestDto : IJsonOnDeserialized
{
    private string _trackingNumber = string.Empty;

    [JsonPropertyName("trackingNumber")]
    [JsonRequired]
    [Required]
    [StringLength(40, MinimumLength = 1)]
    [RegularExpression(@"\S")]
    public string TrackingNumber
    {
        get => _trackingNumber;
        set => _trackingNumber = value?.Trim() ?? string.Empty;
    }

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (string.IsNullOrWhiteSpace(_trackingNumber))
        {
            throw new JsonException("A tracking number is required.");
        }

        if (_trackingNumber.Length > 40)
        {
            throw new JsonException(
                "The tracking number must not exceed 40 characters.");
        }
    }
}

public sealed class TrackParcelToolResponseDto
{
    public string TrackingNumber { get; set; } = string.Empty;

    public string CurrentStatusName { get; set; } = string.Empty;

    public string CurrentStatusCode { get; set; } = string.Empty;

    public string? OriginHubName { get; set; }

    public string? DestinationHubName { get; set; }

    public string? CurrentHubName { get; set; }

    public DateTime? EventAt { get; set; }
}

public sealed class GetParcelDetailsToolResponseDto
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
}

public sealed class GetParcelStatusHistoryToolResponseDto
{
    public string TrackingNumber { get; set; } = string.Empty;

    public IReadOnlyList<ParcelStatusHistoryEventToolDto> StatusEvents { get; set; } =
        Array.Empty<ParcelStatusHistoryEventToolDto>();
}

public sealed class ParcelFunctionToolExecutionResultDto
{
    public bool Success { get; set; }

    public string? ErrorCode { get; set; }

    public string? ErrorMessage { get; set; }

    public object? Data { get; set; }
}

public sealed class ParcelStatusHistoryEventToolDto
{
    public string StatusName { get; set; } = string.Empty;

    public string StatusCode { get; set; } = string.Empty;

    public DateTime EventAt { get; set; }

    public string? HubName { get; set; }
}
