namespace MasstransitDashboard.Sagas.Events;

public record StartRectificationProcessing
{
    public Guid CorrelationId { get; init; }
    public Guid UploadOperationId { get; init; }
}
