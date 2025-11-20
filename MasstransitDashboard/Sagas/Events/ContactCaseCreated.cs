namespace MasstransitDashboard.Sagas.Events;

public record ContactCaseCreated
{
    public Guid CorrelationId { get; init; }
    public string ContactCaseId { get; init; } = string.Empty;
}
