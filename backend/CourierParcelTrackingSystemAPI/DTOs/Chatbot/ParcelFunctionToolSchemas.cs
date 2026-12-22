using System.Text.Json.Serialization;

namespace CourierParcelTrackingSystem.API.DTOs.Chatbot;

public static class ParcelFunctionToolSchemas
{
    private const string TrackingNumberDescription =
        "The parcel tracking number provided by the user.";

    public static IReadOnlyList<GroqFunctionToolSchemaDto> All { get; } =
        Array.AsReadOnly(new[]
        {
            CreateTool(
                "TrackParcel",
                "Retrieve the current status and tracking location for a parcel using its tracking number."),
            CreateTool(
                "GetParcelDetails",
                "Retrieve permitted, non-sensitive parcel details using its tracking number."),
            CreateTool(
                "GetParcelStatusHistory",
                "Retrieve the status event history for a parcel using its tracking number.")
        });

    private static GroqFunctionToolSchemaDto CreateTool(
        string name,
        string description) =>
        new(
            "function",
            new GroqFunctionDefinitionSchemaDto(
                name,
                description,
                new GroqFunctionParametersSchemaDto(
                    "object",
                    new Dictionary<string, GroqFunctionPropertySchemaDto>
                    {
                        ["trackingNumber"] = new(
                            "string",
                            TrackingNumberDescription,
                            1,
                            40,
                            @"\S")
                    },
                    new[] { "trackingNumber" },
                    AdditionalProperties: false)));
}

public static class OperationalFunctionToolSchemas
{
    private static readonly string[] ReportPeriods =
    {
        "all_time",
        "today",
        "this_week",
        "this_month",
        "custom"
    };

    public static IReadOnlyList<GroqFunctionToolSchemaDto> All { get; } =
        Array.AsReadOnly(new[]
        {
            CreateTool(
                "GetParcelStatistics",
                "Get actual parcel counts grouped by current status. Relative periods are calculated by the server; custom dates use parcel booking dates.",
                new Dictionary<string, GroqFunctionPropertySchemaDto>
                {
                    ["period"] = new(
                        "string",
                        "Use all_time for current system totals, today, this_week, this_month, or custom.",
                        EnumValues: ReportPeriods),
                    ["fromDate"] = DateProperty(
                        "Inclusive start date, required with toDate when period is custom."),
                    ["toDate"] = DateProperty(
                        "Inclusive end date, required with fromDate when period is custom.")
                },
                new[] { "period" }),
            CreateTool(
                "GetParcelDeliveryReport",
                "Get actual successful delivery parcel counts and failed delivery attempt counts for a period. Relative periods are calculated by the server; custom dates use delivery event dates.",
                new Dictionary<string, GroqFunctionPropertySchemaDto>
                {
                    ["period"] = new(
                        "string",
                        "Use all_time, today, this_week, this_month, or custom.",
                        EnumValues: ReportPeriods),
                    ["fromDate"] = DateProperty(
                        "Inclusive start date, required with toDate when period is custom."),
                    ["toDate"] = DateProperty(
                        "Inclusive end date, required with fromDate when period is custom.")
                },
                new[] { "period" }),
            CreateTool(
                "GetCourierStatistics",
                "Get total, active, inactive, and active couriers marked available counts from current courier records.",
                new Dictionary<string, GroqFunctionPropertySchemaDto>(),
                Array.Empty<string>()),
            CreateTool(
                "GetCouriersByStatus",
                "List current non-deleted courier records filtered by account status and optional IsAvailable flag. IsAvailable does not guarantee eligibility for a specific parcel assignment.",
                new Dictionary<string, GroqFunctionPropertySchemaDto>
                {
                    ["status"] = new(
                        "string",
                        "Courier account status to include.",
                        EnumValues: new[] { "active", "inactive", "all" }),
                    ["availability"] = new(
                        "string",
                        "Filter the separate IsAvailable flag.",
                        EnumValues: new[] { "any", "available", "unavailable" }),
                    ["limit"] = new(
                        "integer",
                        "Maximum number of courier records to include (1-50).",
                        Minimum: 1,
                        Maximum: 50)
                },
                new[] { "status" })
        });

    private static GroqFunctionToolSchemaDto CreateTool(
        string name,
        string description,
        IReadOnlyDictionary<string, GroqFunctionPropertySchemaDto> properties,
        IReadOnlyList<string> required) =>
        new(
            "function",
            new GroqFunctionDefinitionSchemaDto(
                name,
                description,
                new GroqFunctionParametersSchemaDto(
                    "object",
                    properties,
                    required,
                    AdditionalProperties: false)));

    private static GroqFunctionPropertySchemaDto DateProperty(
        string description) =>
        new(
            "string",
            description,
            MinLength: 10,
            MaxLength: 10,
            Pattern: @"^\d{4}-\d{2}-\d{2}$",
            Format: "date");
}

public static class BookingAgentFunctionToolSchemas
{
    public static IReadOnlyList<GroqFunctionToolSchemaDto> All { get; } =
        Array.AsReadOnly(new[]
        {
            new GroqFunctionToolSchemaDto(
                "function",
                new GroqFunctionDefinitionSchemaDto(
                    "GetCustomerDetailsWithBookings",
                    "Retrieve one customer's permitted details and parcel booking history using the exact Customer Code provided by the user. Search only that value; do not enumerate customers.",
                    new GroqFunctionParametersSchemaDto(
                        "object",
                        new Dictionary<string, GroqFunctionPropertySchemaDto>
                        {
                            ["customerCode"] = new(
                                "string",
                                "The exact Customer Code supplied by the user (for example CUS001 or the generated CUS-<12 characters> format).",
                                MinLength: 1,
                                MaxLength: 30,
                                Pattern: @"^[A-Za-z0-9][A-Za-z0-9-]{0,29}$")
                        },
                        new[] { "customerCode" },
                        AdditionalProperties: false)))
        });
}

public sealed record GroqFunctionToolSchemaDto(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("function")] GroqFunctionDefinitionSchemaDto Function);

public sealed record GroqFunctionDefinitionSchemaDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("parameters")] GroqFunctionParametersSchemaDto Parameters);

public sealed record GroqFunctionParametersSchemaDto(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("properties")] IReadOnlyDictionary<string, GroqFunctionPropertySchemaDto> Properties,
    [property: JsonPropertyName("required")] IReadOnlyList<string> Required,
    [property: JsonPropertyName("additionalProperties")] bool AdditionalProperties);

public sealed record GroqFunctionPropertySchemaDto(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("description")] string Description,
    [property: JsonPropertyName("minLength")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? MinLength = null,
    [property: JsonPropertyName("maxLength")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? MaxLength = null,
    [property: JsonPropertyName("pattern")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Pattern = null,
    [property: JsonPropertyName("enum")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<string>? EnumValues = null,
    [property: JsonPropertyName("minimum")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? Minimum = null,
    [property: JsonPropertyName("maximum")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? Maximum = null,
    [property: JsonPropertyName("format")]
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Format = null);
