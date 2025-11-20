namespace MasstransitDashboard.Sagas.Events;

public class RetryAttachmentProcessing
{
    public Guid CorrelationId { get; set; }
}
