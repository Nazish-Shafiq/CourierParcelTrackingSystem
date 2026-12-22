using System.Text.Json;
using System.Text.Json.Serialization;

namespace CourierParcelTrackingSystem.API.DTOs.Chatbot;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CustomerBookingHistoryToolRequestDto : IJsonOnDeserialized
{
    [JsonPropertyName("customerCode")]
    [JsonRequired]
    public string CustomerCode { get; set; } = string.Empty;

    void IJsonOnDeserialized.OnDeserialized()
    {
        CustomerCode = CustomerCode.Trim();

        if (CustomerCode.Length is < 1 or > 30 ||
            !System.Text.RegularExpressions.Regex.IsMatch(
                CustomerCode,
                @"^[A-Za-z0-9][A-Za-z0-9-]{0,29}$",
                System.Text.RegularExpressions.RegexOptions.CultureInvariant))
        {
            throw new JsonException("The customer code format is invalid.");
        }
    }
}

public sealed class CustomerBookingHistoryToolResponseDto
{
    public string CustomerCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public string Phone { get; set; } = string.Empty;

    public DateTime RegisteredAt { get; set; }

    public bool IsActive { get; set; }

    public int TotalBookings { get; set; }

    public IReadOnlyList<CustomerBookingHistoryParcelToolDto> Bookings { get; set; } =
        Array.Empty<CustomerBookingHistoryParcelToolDto>();
}

public sealed class CustomerBookingHistoryParcelToolDto
{
    public string TrackingNumber { get; set; } = string.Empty;

    public DateTime BookingDate { get; set; }

    public string? OriginHub { get; set; }

    public string? DestinationHub { get; set; }

    public decimal TotalWeightKg { get; set; }

    public string CurrentStatus { get; set; } = string.Empty;

    public string CurrentStatusCode { get; set; } = string.Empty;

    public DateTime? LatestStatusUpdate { get; set; }
}
