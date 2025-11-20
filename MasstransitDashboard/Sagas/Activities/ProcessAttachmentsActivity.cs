using MassTransit;
using MasstransitDashboard.Sagas.Events;

namespace MasstransitDashboard.Sagas.Activities;

public class ProcessAttachmentsActivity : IStateMachineActivity<MoveDocumentProcessingState>
{
    private readonly ILogger<ProcessAttachmentsActivity> _logger;

    public ProcessAttachmentsActivity(ILogger<ProcessAttachmentsActivity> logger)
    {
        _logger = logger;
    }

    public void Probe(ProbeContext context)
    {
        context.CreateScope("process-attachments");
    }

    public void Accept(StateMachineVisitor visitor)
    {
        visitor.Visit(this);
    }

    public async Task Execute(BehaviorContext<MoveDocumentProcessingState> context, IBehavior<MoveDocumentProcessingState> next)
    {
        await Execute(context);
        await next.Execute(context);
    }

    public async Task Execute<T>(BehaviorContext<MoveDocumentProcessingState, T> context, IBehavior<MoveDocumentProcessingState, T> next)
        where T : class
    {
        await Execute(context);
        await next.Execute(context);
    }

    public Task Faulted<TException>(BehaviorExceptionContext<MoveDocumentProcessingState, TException> context,
        IBehavior<MoveDocumentProcessingState> next) where TException : Exception
    {
        return next.Faulted(context);
    }

    public Task Faulted<T, TException>(BehaviorExceptionContext<MoveDocumentProcessingState, T, TException> context,
        IBehavior<MoveDocumentProcessingState, T> next) where T : class where TException : Exception
    {
        return next.Faulted(context);
    }

    private async Task Execute(BehaviorContext<MoveDocumentProcessingState> context)
    {
        // Parse upload operation IDs from comma-separated string
        var uploadOperationIds = string.IsNullOrEmpty(context.Saga.UploadOperationIds)
            ? new List<Guid>()
            : context.Saga.UploadOperationIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(Guid.Parse)
                .ToList();

        _logger.LogInformation("Processing attachments for saga {CorrelationId} with {Count} upload operations",
            context.Saga.CorrelationId,
            uploadOperationIds.Count);

        try
        {
            if (uploadOperationIds.Count == 0)
            {
                _logger.LogInformation("No upload operations to process for saga {CorrelationId}", context.Saga.CorrelationId);
                context.Saga.DocumentIdentifiers = string.Empty;
                context.Saga.ErrorMessage = null;
                return;
            }

            // Simulate processing each upload operation
            var allDocumentIds = new List<string>();
            var failedCount = 0;

            foreach (var uploadOpId in uploadOperationIds)
            {
                await Task.Delay(100); // Simulate processing time per upload

                // Simulate random success/failure per upload (80% success rate)
                var random = Random.Shared.Next(100);
                var success = random > 20;

                if (success)
                {
                    // Generate document identifier for this upload
                    var docId = $"DOC-{Guid.NewGuid().ToString()[..8].ToUpper()}";
                    allDocumentIds.Add(docId);
                    _logger.LogInformation("Upload operation {UploadOperationId} processed successfully. Generated document: {DocumentId}",
                        uploadOpId, docId);
                }
                else
                {
                    failedCount++;
                    _logger.LogWarning("Upload operation {UploadOperationId} failed due to simulated error", uploadOpId);
                }
            }

            // Only succeed if ALL uploads succeeded
            if (failedCount == 0)
            {
                var documentIdentifiers = string.Join(", ", allDocumentIds);
                _logger.LogInformation("All {Count} upload operations processed successfully. Generated documents: {DocumentIdentifiers}",
                    uploadOperationIds.Count, documentIdentifiers);

                context.Saga.DocumentIdentifiers = documentIdentifiers;
                context.Saga.ErrorMessage = null;
            }
            else
            {
                var errorMessage = $"Failed to process {failedCount} of {uploadOperationIds.Count} upload operations";
                _logger.LogWarning("Processing failed for saga {CorrelationId}: {Error}",
                    context.Saga.CorrelationId, errorMessage);

                context.Saga.DocumentIdentifiers = string.Empty;
                context.Saga.ErrorMessage = errorMessage;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing upload operations for saga {CorrelationId}", context.Saga.CorrelationId);

            context.Saga.DocumentIdentifiers = string.Empty;
            context.Saga.ErrorMessage = ex.Message;
        }
    }
}
