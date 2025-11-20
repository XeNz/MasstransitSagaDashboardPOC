namespace MasstransitDashboard.Sagas.Events;

public record MoveFileCreated
{
    public Guid CorrelationId { get; init; }
    public string MoveFileId { get; init; } = string.Empty;
}
