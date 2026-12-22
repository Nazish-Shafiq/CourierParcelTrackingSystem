using System.Text.Json;
using System.Text.Json.Serialization;

namespace CourierParcelTrackingSystem.API.DTOs.Chatbot;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ReportPeriodToolRequestDto : IJsonOnDeserialized
{
    [JsonPropertyName("period")]
    [JsonRequired]
    public string Period { get; set; } = string.Empty;

    [JsonPropertyName("fromDate")]
    public DateOnly? FromDate { get; set; }

    [JsonPropertyName("toDate")]
    public DateOnly? ToDate { get; set; }

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (string.IsNullOrWhiteSpace(Period))
        {
            throw new JsonException("A report period is required.");
        }

        Period = Period.Trim().ToLowerInvariant();
        if (Period is not ("all_time" or "today" or "this_week" or "this_month" or "custom"))
        {
            throw new JsonException("The report period is not supported.");
        }

        if (Period == "custom")
        {
            if (!FromDate.HasValue ||
                !ToDate.HasValue ||
                FromDate.Value > ToDate.Value)
            {
                throw new JsonException(
                    "Custom report periods require an ordered fromDate and toDate.");
            }
        }
        else if (FromDate.HasValue || ToDate.HasValue)
        {
            throw new JsonException(
                "fromDate and toDate are only supported with the custom period.");
        }
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class CourierStatusToolRequestDto : IJsonOnDeserialized
{
    [JsonPropertyName("status")]
    [JsonRequired]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("availability")]
    public string Availability { get; set; } = "any";

    [JsonPropertyName("limit")]
    public int Limit { get; set; } = 25;

    void IJsonOnDeserialized.OnDeserialized()
    {
        if (string.IsNullOrWhiteSpace(Status) ||
            string.IsNullOrWhiteSpace(Availability))
        {
            throw new JsonException(
                "Courier status and availability values cannot be empty.");
        }

        Status = Status.Trim().ToLowerInvariant();
        Availability = Availability.Trim().ToLowerInvariant();

        if (Status is not ("active" or "inactive" or "all"))
        {
            throw new JsonException(
                "Courier status must be active, inactive, or all.");
        }

        if (Availability is not ("any" or "available" or "unavailable"))
        {
            throw new JsonException(
                "Courier availability must be any, available, or unavailable.");
        }

        if (Limit is < 1 or > 50)
        {
            throw new JsonException(
                "Courier result limit must be between 1 and 50.");
        }
    }
}

public sealed class CourierFunctionRecordDto
{
    public string EmployeeCode { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string? HubName { get; set; }

    public bool IsActive { get; set; }

    public bool IsAvailable { get; set; }

    public bool HasActiveAssignment { get; set; }
}
