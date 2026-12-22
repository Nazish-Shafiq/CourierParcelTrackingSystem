namespace CourierParcelTrackingSystem.API.Services.Interfaces;

public interface IDocumentExtractionService
{
    Task<string> ExtractTextAsync(
        Stream inputStream,
        string fileExtension,
        CancellationToken cancellationToken = default);
}
