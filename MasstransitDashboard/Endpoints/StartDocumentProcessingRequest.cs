namespace MasstransitDashboard.Endpoints;

/// <summary>
/// Request model for starting a new saga.
/// </summary>
public record StartDocumentProcessingRequest
{
    public List<Guid> UploadOperationIds { get; init; } = new();
}
