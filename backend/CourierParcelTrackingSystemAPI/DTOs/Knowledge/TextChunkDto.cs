namespace CourierParcelTrackingSystem.API.DTOs.Knowledge;

/// <summary>Represents an indexed section of extracted document text.</summary>
public sealed record TextChunkDto(
    int ChunkIndex,
    string Text);
