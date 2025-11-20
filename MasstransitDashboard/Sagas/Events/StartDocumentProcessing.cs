namespace MasstransitDashboard.Sagas.Events;

public record StartDocumentProcessing
{
    public Guid CorrelationId { get; init; }
    public List<Guid> UploadOperationIds { get; init; } = new();
}
