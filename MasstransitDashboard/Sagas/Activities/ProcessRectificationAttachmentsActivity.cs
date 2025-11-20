using MassTransit;
using MasstransitDashboard.Sagas.Events;

namespace MasstransitDashboard.Sagas.Activities;

public class ProcessRectificationAttachmentsActivity : IStateMachineActivity<RectificationDocumentProcessingState>
{
    private readonly ILogger<ProcessRectificationAttachmentsActivity> _logger;

    public ProcessRectificationAttachmentsActivity(ILogger<ProcessRectificationAttachmentsActivity> logger)
    {
        _logger = logger;
    }

    public void Probe(ProbeContext context)
    {
        context.CreateScope("process-rectification-attachments");
    }

    public void Accept(StateMachineVisitor visitor)
    {
        visitor.Visit(this);
    }

    public async Task Execute(BehaviorContext<RectificationDocumentProcessingState> context, IBehavior<RectificationDocumentProcessingState> next)
    {
        await Execute(context);
        await next.Execute(context);
    }

    public async Task Execute<T>(BehaviorContext<RectificationDocumentProcessingState, T> context, IBehavior<RectificationDocumentProcessingState, T> next)
        where T : class
    {
        await Execute(context);
        await next.Execute(context);
    }

    public Task Faulted<TException>(BehaviorExceptionContext<RectificationDocumentProcessingState, TException> context,
        IBehavior<RectificationDocumentProcessingState> next) where TException : Exception
    {
        return next.Faulted(context);
    }

    public Task Faulted<T, TException>(BehaviorExceptionContext<RectificationDocumentProcessingState, T, TException> context,
        IBehavior<RectificationDocumentProcessingState, T> next) where T : class where TException : Exception
    {
        return next.Faulted(context);
    }

    private async Task Execute(BehaviorContext<RectificationDocumentProcessingState> context)
    {
        _logger.LogInformation("Processing rectification attachments for saga {CorrelationId} with upload operation {UploadOperationId}",
            context.Saga.CorrelationId,
            context.Saga.UploadOperationId);

        try
        {
            // Simulate processing the upload operation
            await Task.Delay(250);

            // Simulate random success/failure
            var random = Random.Shared.Next(100);
            var success = random > 20; // 80% success rate

            if (success)
            {
                // Generate comma-separated document identifiers (rectification docs have different prefix)
                var documentCount = Random.Shared.Next(1, 4); // 1-3 documents for rectifications
                var documentIds = Enumerable.Range(1, documentCount)
                    .Select(_ => $"RDOC-{Guid.NewGuid().ToString()[..8].ToUpper()}")
                    .ToList();

                var documentIdentifiers = string.Join(", ", documentIds);

                _logger.LogInformation("Rectification upload operation {UploadOperationId} processed successfully. Generated documents: {DocumentIdentifiers}",
                    context.Saga.UploadOperationId,
                    documentIdentifiers);

                await context.Publish(new AttachmentsProcessed
                {
                    CorrelationId = context.Saga.CorrelationId,
                    DocumentIdentifiers = documentIdentifiers,
                    Success = true
                });
            }
            else
            {
                var errorMessage = "Failed to process rectification upload operation due to simulated error";
                _logger.LogWarning("Rectification upload operation {UploadOperationId} failed: {Error}",
                    context.Saga.UploadOperationId,
                    errorMessage);

                await context.Publish(new AttachmentsProcessed
                {
                    CorrelationId = context.Saga.CorrelationId,
                    DocumentIdentifiers = string.Empty,
                    Success = false,
                    ErrorMessage = errorMessage
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing rectification upload operation {UploadOperationId}", context.Saga.UploadOperationId);

            await context.Publish(new AttachmentsProcessed
            {
                CorrelationId = context.Saga.CorrelationId,
                DocumentIdentifiers = string.Empty,
                Success = false,
                ErrorMessage = ex.Message
            });
        }
    }
}
