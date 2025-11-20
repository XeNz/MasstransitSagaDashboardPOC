using MassTransit;

namespace MasstransitDashboard.Sagas;

public class MoveDocumentProcessingState : SagaStateMachineInstance
{
    public string CurrentState { get; set; } = null!;

    public string? UploadOperationIds { get; set; } // Stored as comma-separated GUIDs
    public string? DocumentIdentifiers { get; set; }

    public string? ContactCaseId { get; set; }
    public string? MoveFileId { get; set; }

    public DateTime Created { get; set; }
    public DateTime? Completed { get; set; }

    public string? ErrorMessage { get; set; }

    // Retry tracking
    public int AttachmentProcessingRetryCount { get; set; }
    public Guid? RetryTokenId { get; set; }
    public Guid CorrelationId { get; set; }

    // Concurrency token for optimistic locking (PostgreSQL uses timestamp)
    public uint RowVersion { get; set; }
}
