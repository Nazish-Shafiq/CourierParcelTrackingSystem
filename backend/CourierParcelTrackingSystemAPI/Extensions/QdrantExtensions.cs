
using Microsoft.Extensions.Options;
using Qdrant.Client;

namespace CourierParcelTrackingSystem.API.Extensions;

public static class QdrantExtensions
{
    public static IServiceCollection AddQdrant(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Read Qdrant configuration from appsettings.json.
        var host = configuration["Qdrant:Host"];
        var portValue = configuration["Qdrant:Port"];

        if (string.IsNullOrWhiteSpace(host) ||
            !int.TryParse(portValue, out var port) ||
            port <= 0 || port > 65535)
        {
            throw new InvalidOperationException(
                "Valid Qdrant Host and Port configuration is required.");
        }

        // Register Qdrant client as a singleton.
        services.AddSingleton(_ => new QdrantClient(
            host: host,
            port: port,
            https: false));

        return services;
    }
}
