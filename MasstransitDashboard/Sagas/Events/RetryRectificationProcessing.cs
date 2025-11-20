namespace MasstransitDashboard.Sagas.Events;

public record RetryRectificationProcessing
{
    public Guid CorrelationId { get; init; }
}
