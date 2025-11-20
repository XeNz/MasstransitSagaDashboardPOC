namespace MasstransitDashboard.Data;

/// <summary>
/// Unified archive table for all completed sagas.
/// Stores the final state with JSON content for flexibility.
/// </summary>
public class CompletedSagaArchive
{
    public Guid CorrelationId { get; set; }
    public string SagaType { get; set; } = null!; // "Move" or "Rectification"
    public string FinalState { get; set; } = null!; // "Completed" or "Failed"
    public DateTime Created { get; set; }
    public DateTime Completed { get; set; }
    public DateTime ArchivedAt { get; set; }

    /// <summary>
    /// Full saga state serialized as JSON.
    /// Contains all properties like UploadOperationId, DocumentIdentifiers, ErrorMessage, etc.
    /// </summary>
    public string ContentJson { get; set; } = null!;
}
