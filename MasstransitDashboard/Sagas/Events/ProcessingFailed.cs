namespace MasstransitDashboard.Sagas.Events;

public record ProcessingFailed
{
    public Guid CorrelationId { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
}
