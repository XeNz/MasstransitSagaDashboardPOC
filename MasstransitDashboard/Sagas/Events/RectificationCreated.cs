namespace MasstransitDashboard.Sagas.Events;

public record RectificationCreated
{
    public Guid CorrelationId { get; init; }
    public string RectificationId { get; init; } = string.Empty;
}
