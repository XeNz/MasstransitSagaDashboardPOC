namespace MasstransitDashboard.Sagas.Events;

public record AttachmentsProcessed
{
    public Guid CorrelationId { get; init; }
    public string DocumentIdentifiers { get; init; } = string.Empty;
    public bool Success { get; init; }
    public string? ErrorMessage { get; init; }
}
